using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using CodeWalker.GameFiles;
using CodeWalker.Rendering;
using CodeWalker.World;
using SharpDX;
using SharpDX.Direct3D11;

namespace CodeWalker.ScreenshotTool
{
    public class ScreenshotForm : Form, DXForm
    {
        public Form Form => this;

        private Renderer Renderer;
        private Camera camera;
        private Timecycle timecycle;
        private Stopwatch frametimer = new Stopwatch();
        private Entity camEntity = new Entity();

        private YftFile currentYft;
        private uint currentModelHash;
        private Archetype currentArchetype;

        private GameFileCache gameFileCache;
        private bool sceneInited;

        public ScreenshotForm(GameFileCache cache, int width, int height)
        {
            gameFileCache = cache;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            ClientSize = new System.Drawing.Size(width, height);

            Renderer = new Renderer(this, gameFileCache);
            camera = Renderer.camera;
            timecycle = Renderer.timecycle;

            Renderer.controllightdir = true;
            Renderer.lightdirx = 2.25f;
            Renderer.lightdiry = 0.65f;
            Renderer.rendercollisionmeshes = false;
            Renderer.renderclouds = false;
            Renderer.rendermoon = false;
            Renderer.renderskeletons = false;
            Renderer.renderskydome = false;
            Renderer.renderfragwindows = false;
            Renderer.SelectionFlagsTestAll = false;

        }

        public bool InitRendering()
        {
            CreateHandle(); // ensure Form.Handle is valid for SwapChain

            var dxman = Renderer.DXMan;
            dxman.SetMultisampleCount(1);
            dxman.SetClearColor(new Color(0.15f, 0.15f, 0.15f, 1.0f)); // deep gray

            bool ok = Renderer.Init(); // creates device+swapchain (autostart=false, no InitScene)
            if (!ok) return false;

            // Manually call InitScene since we don't use Start() (which would start render loop)
            // Use DXMan.device since Renderer.Device is only set inside DeviceCreated
            InitScene(Renderer.DXMan.device);
            return true;
        }

        public void InitScene(Device device)
        {
            int width = ClientSize.Width;
            int height = ClientSize.Height;

            Renderer.DeviceCreated(device, width, height);

            camera.FollowEntity = camEntity;
            camera.FollowEntity.Position = Vector3.Zero;
            camera.FollowEntity.Orientation = Quaternion.LookAtLH(Vector3.Zero, Vector3.Up, Vector3.ForwardLH);
            camera.TargetDistance = 2.0f;
            camera.CurrentDistance = 2.0f;
            camera.TargetRotation.Y = 0.2f;
            camera.CurrentRotation.Y = 0.2f;
            camera.TargetRotation.X = 0.5f * (float)Math.PI;
            camera.CurrentRotation.X = 0.5f * (float)Math.PI;

            Renderer.shaders.deferred = false;

            sceneInited = true;
            frametimer.Start();
        }

        public void CleanupScene()
        {
            Renderer.DeviceDestroyed();
        }

        public void BuffersResized(int w, int h)
        {
            Renderer.BuffersResized(w, h);
        }

        public void RenderScene(DeviceContext context)
        {
            float elapsed = (float)frametimer.Elapsed.TotalSeconds;
            frametimer.Restart();

            if (!sceneInited) return;

            Renderer.Update(elapsed, 0, 0);
            Renderer.BeginRender(context);

            RenderVehicle();

            Renderer.RenderQueued();
            Renderer.RenderFinalPass();
            Renderer.EndRender();
        }

        public bool ConfirmQuit() => true;

        public void SetVehicle(YftFile yft, uint modelHash)
        {
            currentYft = yft;
            currentModelHash = modelHash;

            // For _hi models, use base name hash for texture lookup
            var namelower = yft.RpfFileEntry?.GetShortNameLower();
            if (namelower?.EndsWith("_hi") ?? false)
            {
                currentModelHash = JenkHash.GenHash(namelower.Substring(0, namelower.Length - 3));
            }

            currentArchetype = null;
            if (currentModelHash != 0 && gameFileCache.IsInited)
            {
                currentArchetype = gameFileCache.GetArchetype(currentModelHash);
            }

            // Position camera based on bounding sphere
            var dr = yft.Fragment?.Drawable;
            if (dr != null)
            {
                var cen = dr.BoundingCenter;
                var rad = dr.BoundingSphereRadius;
                if (currentArchetype != null)
                {
                    cen = currentArchetype.BSCenter;
                    rad = currentArchetype.BSRadius;
                }

                camera.FollowEntity.Position = cen;
                float dist = CameraAngles.ComputeDistance(rad);
                camera.TargetDistance = dist;
                camera.CurrentDistance = dist;
                camera.UpdateProj = true;
            }
        }

        public void SetCameraAngle(string angleName)
        {
            if (!CameraAngles.Angles.TryGetValue(angleName, out var angle))
                throw new ArgumentException($"Unknown angle: {angleName}");

            camera.TargetRotation.X = angle.Azimuth;
            camera.CurrentRotation.X = angle.Azimuth;
            camera.TargetRotation.Y = angle.Elevation;
            camera.CurrentRotation.Y = angle.Elevation;
            camera.UpdateProj = true;
        }

        public void SetFieldOfView(float fovDegrees)
        {
            float fovRadians = fovDegrees * (float)Math.PI / 180f;
            camera.FieldOfView = fovRadians;
            camera.UpdateProj = true;
        }

        public void RenderFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Renderer.DXMan.RenderSingleFrame();
            }
        }

        public void PumpContentThread()
        {
            // Init timecycle if needed
            if (!timecycle.Inited && gameFileCache.IsInited)
            {
                timecycle.Init(gameFileCache, s => { });
                timecycle.SetTime(Renderer.timeofday);
            }

            // Pump both game file cache (YTD/texture loading) and renderable cache (GPU upload)
            int maxIterations = 1000;
            for (int i = 0; i < maxIterations; i++)
            {
                bool gfcPending = gameFileCache.ContentThreadProc();
                bool rcPending = Renderer.ContentThreadProc();
                if (!gfcPending && !rcPending) break;
                Thread.Sleep(1);
            }
        }

        public void SaveScreenshot(string outputPath)
        {
            var device = Renderer.Device;
            var backbuffer = Renderer.DXMan.backbuffer;
            ScreenshotCapture.SavePng(device, backbuffer, outputPath);
        }

        private void RenderVehicle()
        {
            if (currentYft == null || !currentYft.Loaded) return;
            if (currentYft.Fragment == null) return;

            Renderer.RenderFragment(currentArchetype, null, currentYft.Fragment, currentModelHash);
        }

        public void Shutdown()
        {
            frametimer.Stop();
            CleanupScene();
        }
    }
}
