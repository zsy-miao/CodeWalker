using SharpDX;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using CodeWalker.Utils;

namespace CodeWalker.GameFiles
{
    #region POCO Data Models

    public class VehicleExportData
    {
        public GameConfigExport GameConfig;
        public CarVariationsExport CarVariations;
        public FragmentHeaderExport FragmentHeader;
        public HandlingExport Handling;
        public LightExport[] Lights;
        public CarColsLightSettingsExport CarColsLights;
        public SirenSettingsExport SirenSettings;
        public TextureEntry[] Textures;
    }

    public class GameConfigExport
    {
        // Identity
        public string ModelName;
        public string TxdName;
        public string TxdParentName;
        public string HandlingId;
        public string GameName;
        public string VehicleMakeName;
        // Expression/Animation
        public string ExpressionDictName;
        public string ExpressionName;
        public string AnimConvRoofDictName;
        public string AnimConvRoofName;
        public string AnimConvRoofWindowsAffected;
        public string PtfxAssetName;
        public string AudioNameHash;
        public string Layout;
        public string CoverBoundOffsets;
        public string ExplosionInfo;
        public string ScenarioLayout;
        // Cameras
        public string CameraName;
        public string AimCameraName;
        public string BonnetCameraName;
        public string PovCameraName;
        // IK/Camera offsets (Vector3 → float[3])
        public float[] FirstPersonDriveByIKOffset;
        public float[] FirstPersonDriveByUnarmedIKOffset;
        public float[] FirstPersonProjectileDriveByIKOffset;
        public float[] FirstPersonProjectileDriveByPassengerIKOffset;
        public float[] FirstPersonDriveByRightPassengerIKOffset;
        public float[] FirstPersonDriveByRightPassengerUnarmedIKOffset;
        public float[] FirstPersonMobilePhoneOffset;
        public float[] FirstPersonPassengerMobilePhoneOffset;
        public float[] PovCameraOffset;
        public float[] PovCameraVerticalAdjustmentForRollCage;
        public float[] PovPassengerCameraOffset;
        public float[] PovRearPassengerCameraOffset;
        // VFX/View
        public string VfxInfoName;
        public bool ShouldUseCinematicViewMode;
        public bool ShouldCameraTransitionOnClimbUpDown;
        public bool ShouldCameraIgnoreExiting;
        public bool AllowPretendOccupants;
        public bool AllowJoyriding;
        public bool AllowSundayDriving;
        public bool AllowBodyColorMapping;
        // Floats
        public float WheelScale;
        public float WheelScaleRear;
        public float DirtLevelMin;
        public float DirtLevelMax;
        public float EnvEffScaleMin;
        public float EnvEffScaleMax;
        public float EnvEffScaleMin2;
        public float EnvEffScaleMax2;
        public float DamageMapScale;
        public float DamageOffsetScale;
        public float SteerWheelMult;
        public float HDTextureDist;
        public float MinSeatHeight;
        public float IdenticalModelSpawnDistance;
        public float DefaultBodyHealth;
        public float PretendOccupantsScale;
        public float VisibleSpawnDistScale;
        public float TrackerPathWidth;
        public float WeaponForceMult;
        public float Frequency;
        public float BuoyancySphereSizeScale;
        // Ints
        public int MaxNumOfSameColor;
        public int MaxNum;
        // Color
        public float DiffuseTintR, DiffuseTintG, DiffuseTintB, DiffuseTintA;
        // LOD
        public float[] LodDistances;
        // Classification
        public string Swankness;
        public string Type;
        public string PlateType;
        public string DashboardType;
        public string VehicleClass;
        public string WheelType;
        // String arrays
        public string[] Flags;
        public string[] Trailers;
        public string[] AdditionalTrailers;
        public DriverExport[] Drivers;
        public string[] ExtraIncludes;
        public string[] DoorsWithCollisionWhenClosed;
        public string[] DriveableDoors;
        public string[] RequiredExtras;
        public string[] Rewards;
        public string[] CinematicPartCamera;
        public string[] FirstPersonDrivebyData;
        // Booleans
        public bool BumpersNeedToCollideWithMap;
        public bool NeedsRopeTexture;
        // Misc
        public string NmBraceOverrideSet;
        public float[] BuoyancySphereOffset;
        public RagdollThresholdExport OverrideRagdollThreshold;
    }

    public class DriverExport
    {
        public string DriverName;
        public string NpcName;
    }

    public class RagdollThresholdExport
    {
        public int MinComponent;
        public int MaxComponent;
        public float ThresholdMult;
    }

    public class CarVariationsExport
    {
        public ColorVariationExport[] Colors;
        public string[] Kits;
        public string[] WindowsWithExposedEdges;
        public PlateProbabilityExport[] PlateProbabilities;
        public int LightSettings;
        public int SirenSettings;
    }

    public class ColorVariationExport
    {
        public byte[] Indices;
        public bool[] Liveries;
    }

    public class PlateProbabilityExport
    {
        public string Name;
        public uint Value;
    }

    public class FragmentHeaderExport
    {
        public string Name;
        public float[] BoundingSphereCenter;
        public float BoundingSphereRadius;
        public float GravityFactor;
        public float BuoyancyFactor;
    }

    public class LightExport
    {
        public float[] Position;
        public float[] Direction;
        public float[] Tangent;
        public int ColorR, ColorG, ColorB;
        public int Flashiness;
        public float Intensity;
        public uint Flags;
        public int BoneId;
        public string Type;
        public int GroupId;
        public uint TimeFlags;
        public float Falloff;
        public float FalloffExponent;
        public float[] CullingPlaneNormal;
        public float CullingPlaneOffset;
        public int ShadowBlur;
        public float VolumeIntensity;
        public float VolumeSizeScale;
        public int VolumeOuterColorR, VolumeOuterColorG, VolumeOuterColorB;
        public int LightHash;
        public float VolumeOuterIntensity;
        public float CoronaSize;
        public float VolumeOuterExponent;
        public int LightFadeDistance;
        public int ShadowFadeDistance;
        public int SpecularFadeDistance;
        public int VolumetricFadeDistance;
        public float ShadowNearClip;
        public float CoronaIntensity;
        public float CoronaZBias;
        public float ConeInnerAngle;
        public float ConeOuterAngle;
        public float[] Extent;
        public string ProjectedTextureHash;
    }

    public class TextureEntry
    {
        public string Name;
        public int Width;
        public int Height;
        public string Format;
        public int MipLevels;
        public string RelativePath;
        public string Source;
    }

    public class HandlingExport
    {
        public string HandlingName;
        // Body
        public float Mass;
        public float InitialDragCoeff;
        public float PercentSubmerged;
        public float[] CentreOfMassOffset;
        public float[] InertiaMultiplier;
        // Transmission
        public float DriveBiasFront;
        public int InitialDriveGears;
        public float InitialDriveForce;
        public float DriveInertia;
        public float ClutchChangeRateScaleUpShift;
        public float ClutchChangeRateScaleDownShift;
        public float InitialDriveMaxFlatVel;
        // Brakes
        public float BrakeForce;
        public float BrakeBiasFront;
        public float HandBrakeForce;
        // Steering
        public float SteeringLock;
        // Traction
        public float TractionCurveMax;
        public float TractionCurveMin;
        public float TractionCurveLateral;
        public float TractionSpringDeltaMax;
        public float LowSpeedTractionLossMult;
        public float CamberStiffness;
        public float TractionBiasFront;
        public float TractionLossMult;
        // Suspension
        public float SuspensionForce;
        public float SuspensionCompDamp;
        public float SuspensionReboundDamp;
        public float SuspensionUpperLimit;
        public float SuspensionLowerLimit;
        public float SuspensionRaise;
        public float SuspensionBiasFront;
        // Anti-roll
        public float AntiRollBarForce;
        public float AntiRollBarBiasFront;
        public float RollCentreHeightFront;
        public float RollCentreHeightRear;
        // Damage
        public float CollisionDamageMult;
        public float WeaponDamageMult;
        public float DeformationDamageMult;
        public float EngineDamageMult;
        // Misc
        public float PetrolTankVolume;
        public float OilVolume;
        public float SeatOffsetDistX;
        public float SeatOffsetDistY;
        public float SeatOffsetDistZ;
        public int MonetaryValue;
        // Flags
        public string ModelFlags;
        public string HandlingFlags;
        public string DamageFlags;
        // AI
        public string AIHandling;
        // Newer fields
        public float WeaponDamageScaledToVehHealthMult;
        public float DownforceModifier;
        public float PopUpLightRotation;
        public float RocketBoostCapacity;
        public float BoostMaxSpeed;
        // Sub handling data
        public SubHandlingExport[] SubHandlingData;
        // Extra fields
        public Dictionary<string, string> ExtraFields;
    }

    public class SubHandlingExport
    {
        public string Type;
        public Dictionary<string, object> Data;
    }

    public class CarColsLightSettingsExport
    {
        public byte Id;
        public string Name;
        public VehicleLightExport HeadLight;
        public VehicleLightExport TailLight;
        public VehicleLightExport Indicator;
        public VehicleLightExport ReversingLight;
        public VehicleCoronaExport HeadLightCorona;
        public VehicleCoronaExport TailLightCorona;
        public VehicleCoronaExport TailLightMiddleCorona;
        public VehicleCoronaExport RearIndicatorCorona;
        public VehicleCoronaExport FrontIndicatorCorona;
        public VehicleCoronaExport ReversingLightCorona;
    }

    public class VehicleLightExport
    {
        public float Intensity;
        public float FalloffMax;
        public float FalloffExponent;
        public float InnerConeAngle;
        public float OuterConeAngle;
        public bool EmmissiveBoost;
        public string Color;
        public string TextureName;
        public bool MirrorTexture;
    }

    public class VehicleCoronaExport
    {
        public float Size;
        public float SizeFar;
        public float Intensity;
        public float IntensityFar;
        public string Color;
        public byte NumCoronas;
        public byte DistBetweenCoronas;
        public byte DistBetweenCoronasFar;
        public float XRotation;
        public float YRotation;
        public float ZRotation;
        public float ZBias;
        public bool PullCoronaIn;
    }

    public class SirenSettingsExport
    {
        public byte Id;
        public string Name;
        public float TimeMultiplier;
        public float LightFalloffMax;
        public float LightFalloffExponent;
        public float LightInnerConeAngle;
        public float LightOuterConeAngle;
        public float LightOffset;
        public string TextureName;
        public uint SequencerBpm;
        public SirenSequencerExport LeftHeadLight;
        public SirenSequencerExport RightHeadLight;
        public SirenSequencerExport LeftTailLight;
        public SirenSequencerExport RightTailLight;
        public byte LeftHeadLightMultiples;
        public byte RightHeadLightMultiples;
        public byte LeftTailLightMultiples;
        public byte RightTailLightMultiples;
        public bool UseRealLights;
        public SirenLightExport[] Sirens;
    }

    public class SirenSequencerExport
    {
        public uint Sequencer;
    }

    public class SirenLightExport
    {
        public SirenRotationExport Rotation;
        public SirenRotationExport Flashiness;
        public SirenCoronaExport Corona;
        public string Color;
        public float Intensity;
        public byte LightGroup;
        public bool Rotate;
        public bool Scale;
        public byte ScaleFactor;
        public bool Flash;
        public bool Light;
        public bool SpotLight;
        public bool CastShadows;
    }

    public class SirenRotationExport
    {
        public float Delta;
        public float Start;
        public float Speed;
        public uint Sequencer;
        public byte Multiples;
        public bool Direction;
        public bool SyncToBpm;
    }

    public class SirenCoronaExport
    {
        public float Intensity;
        public float Size;
        public float Pull;
        public bool FaceCamera;
    }

    #endregion

    public static class VehicleDataExtractor
    {
        public static VehicleExportData Extract(VehicleInitData initData, YftFile yft,
            CVehicleModelInfoVariation_418053801 carVar = null, CHandlingDataItem handling = null,
            vehicleLightSettings carColsLights = null, sirenSettings sirenData = null)
        {
            var data = new VehicleExportData();

            if (initData != null)
                data.GameConfig = ExtractGameConfig(initData);

            if (carVar != null)
                data.CarVariations = ExtractCarVariations(carVar);

            if (handling != null)
                data.Handling = ExtractHandling(handling);

            if (yft?.Fragment != null)
            {
                data.FragmentHeader = ExtractFragmentHeader(yft.Fragment);

                if (yft.Fragment.LightAttributes?.data_items != null)
                {
                    var lights = new List<LightExport>();
                    foreach (var la in yft.Fragment.LightAttributes.data_items)
                        lights.Add(ExtractLight(la));
                    data.Lights = lights.ToArray();
                }
            }

            if (carColsLights != null)
                data.CarColsLights = ExtractCarColsLights(carColsLights);

            if (sirenData != null)
                data.SirenSettings = ExtractSirenSettings(sirenData);

            return data;
        }

        public static string GetYftXml(YftFile yft)
        {
            return YftXml.GetXml(yft);
        }

        public static TextureEntry[] ExportTextures(YftFile yft, string outputDir,
            YtdFile externalYtd = null, string externalYtdName = null)
        {
            var entries = new List<TextureEntry>();
            var exportedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var texDir = Path.Combine(outputDir, "textures");
            Directory.CreateDirectory(texDir);

            // Export embedded textures from .yft
            var drawable = yft?.Fragment?.Drawable;
            if (drawable?.ShaderGroup?.TextureDictionary?.Textures?.data_items != null)
            {
                foreach (var tex in drawable.ShaderGroup.TextureDictionary.Textures.data_items)
                {
                    var entry = ExportSingleTexture(tex, texDir, "embedded");
                    if (entry != null)
                    {
                        entries.Add(entry);
                        exportedNames.Add(entry.Name);
                    }
                }
            }

            // Export external YTD textures
            if (externalYtd?.TextureDict?.Textures?.data_items != null)
            {
                var source = externalYtdName ?? "external.ytd";
                foreach (var tex in externalYtd.TextureDict.Textures.data_items)
                {
                    if (tex == null) continue;
                    if (exportedNames.Contains(tex.Name ?? "")) continue;
                    var entry = ExportSingleTexture(tex, texDir, source);
                    if (entry != null)
                    {
                        entries.Add(entry);
                        exportedNames.Add(entry.Name);
                    }
                }
            }

            return entries.ToArray();
        }

        private static TextureEntry ExportSingleTexture(Texture tex, string texDir, string source)
        {
            if (tex == null) return null;
            try
            {
                var dds = DDSIO.GetDDSFile(tex);
                var filename = (tex.Name ?? "unknown") + ".dds";
                var filepath = Path.Combine(texDir, filename);
                File.WriteAllBytes(filepath, dds);

                return new TextureEntry
                {
                    Name = tex.Name,
                    Width = tex.Width,
                    Height = tex.Height,
                    Format = tex.Format.ToString(),
                    MipLevels = tex.Levels,
                    RelativePath = "textures/" + filename,
                    Source = source,
                };
            }
            catch { return null; }
        }

        public static string ToJson(VehicleExportData data, bool prettyPrint = true)
        {
            var jw = new JsonWriter(prettyPrint);
            jw.BeginObject();
            jw.KeyValue("schemaVersion", 4);

            WriteGameConfig(jw, data.GameConfig);
            WriteCarVariations(jw, data.CarVariations);
            WriteFragmentHeader(jw, data.FragmentHeader);
            WriteHandling(jw, data.Handling);
            WriteLights(jw, data.Lights);
            WriteCarColsLights(jw, data.CarColsLights);
            WriteSirenSettings(jw, data.SirenSettings);
            WriteTextures(jw, data.Textures);

            jw.EndObject();
            return jw.ToString();
        }

        #region GameConfig Extraction

        private static GameConfigExport ExtractGameConfig(VehicleInitData v)
        {
            return new GameConfigExport
            {
                ModelName = v.modelName,
                TxdName = v.txdName,
                HandlingId = v.handlingId,
                GameName = v.gameName,
                VehicleMakeName = v.vehicleMakeName,
                ExpressionDictName = v.expressionDictName,
                ExpressionName = v.expressionName,
                AnimConvRoofDictName = v.animConvRoofDictName,
                AnimConvRoofName = v.animConvRoofName,
                AnimConvRoofWindowsAffected = v.animConvRoofWindowsAffected,
                PtfxAssetName = v.ptfxAssetName,
                AudioNameHash = v.audioNameHash,
                Layout = v.layout,
                CoverBoundOffsets = v.coverBoundOffsets,
                ExplosionInfo = v.explosionInfo,
                ScenarioLayout = v.scenarioLayout,
                CameraName = v.cameraName,
                AimCameraName = v.aimCameraName,
                BonnetCameraName = v.bonnetCameraName,
                PovCameraName = v.povCameraName,
                FirstPersonDriveByIKOffset = Vec3(v.FirstPersonDriveByIKOffset),
                FirstPersonDriveByUnarmedIKOffset = Vec3(v.FirstPersonDriveByUnarmedIKOffset),
                FirstPersonProjectileDriveByIKOffset = Vec3(v.FirstPersonProjectileDriveByIKOffset),
                FirstPersonProjectileDriveByPassengerIKOffset = Vec3(v.FirstPersonProjectileDriveByPassengerIKOffset),
                FirstPersonDriveByRightPassengerIKOffset = Vec3(v.FirstPersonDriveByRightPassengerIKOffset),
                FirstPersonDriveByRightPassengerUnarmedIKOffset = Vec3(v.FirstPersonDriveByRightPassengerUnarmedIKOffset),
                FirstPersonMobilePhoneOffset = Vec3(v.FirstPersonMobilePhoneOffset),
                FirstPersonPassengerMobilePhoneOffset = Vec3(v.FirstPersonPassengerMobilePhoneOffset),
                PovCameraOffset = Vec3(v.PovCameraOffset),
                PovCameraVerticalAdjustmentForRollCage = Vec3(v.PovCameraVerticalAdjustmentForRollCage),
                PovPassengerCameraOffset = Vec3(v.PovPassengerCameraOffset),
                PovRearPassengerCameraOffset = Vec3(v.PovRearPassengerCameraOffset),
                VfxInfoName = v.vfxInfoName,
                ShouldUseCinematicViewMode = v.shouldUseCinematicViewMode,
                ShouldCameraTransitionOnClimbUpDown = v.shouldCameraTransitionOnClimbUpDown,
                ShouldCameraIgnoreExiting = v.shouldCameraIgnoreExiting,
                AllowPretendOccupants = v.AllowPretendOccupants,
                AllowJoyriding = v.AllowJoyriding,
                AllowSundayDriving = v.AllowSundayDriving,
                AllowBodyColorMapping = v.AllowBodyColorMapping,
                WheelScale = v.wheelScale,
                WheelScaleRear = v.wheelScaleRear,
                DirtLevelMin = v.dirtLevelMin,
                DirtLevelMax = v.dirtLevelMax,
                EnvEffScaleMin = v.envEffScaleMin,
                EnvEffScaleMax = v.envEffScaleMax,
                EnvEffScaleMin2 = v.envEffScaleMin2,
                EnvEffScaleMax2 = v.envEffScaleMax2,
                DamageMapScale = v.damageMapScale,
                DamageOffsetScale = v.damageOffsetScale,
                SteerWheelMult = v.steerWheelMult,
                HDTextureDist = v.HDTextureDist,
                MinSeatHeight = v.minSeatHeight,
                IdenticalModelSpawnDistance = v.identicalModelSpawnDistance,
                DefaultBodyHealth = v.defaultBodyHealth,
                PretendOccupantsScale = v.pretendOccupantsScale,
                VisibleSpawnDistScale = v.visibleSpawnDistScale,
                TrackerPathWidth = v.trackerPathWidth,
                WeaponForceMult = v.weaponForceMult,
                Frequency = v.frequency,
                BuoyancySphereSizeScale = v.buoyancySphereSizeScale,
                MaxNumOfSameColor = v.maxNumOfSameColor,
                MaxNum = v.maxNum,
                DiffuseTintR = v.diffuseTint.Red,
                DiffuseTintG = v.diffuseTint.Green,
                DiffuseTintB = v.diffuseTint.Blue,
                DiffuseTintA = v.diffuseTint.Alpha,
                LodDistances = v.lodDistances,
                Swankness = v.swankness,
                Type = v.type,
                PlateType = v.plateType,
                DashboardType = v.dashboardType,
                VehicleClass = v.vehicleClass,
                WheelType = v.wheelType,
                Flags = v.flags,
                Trailers = v.trailers,
                AdditionalTrailers = v.additionalTrailers,
                Drivers = ExtractDrivers(v.drivers),
                ExtraIncludes = v.extraIncludes,
                DoorsWithCollisionWhenClosed = v.doorsWithCollisionWhenClosed,
                DriveableDoors = v.driveableDoors,
                RequiredExtras = v.requiredExtras,
                Rewards = v.rewards,
                CinematicPartCamera = v.cinematicPartCamera,
                FirstPersonDrivebyData = v.firstPersonDrivebyData,
                BumpersNeedToCollideWithMap = v.bumpersNeedToCollideWithMap,
                NeedsRopeTexture = v.needsRopeTexture,
                NmBraceOverrideSet = v.NmBraceOverrideSet,
                BuoyancySphereOffset = Vec3(v.buoyancySphereOffset),
                OverrideRagdollThreshold = ExtractRagdollThreshold(v.pOverrideRagdollThreshold),
            };
        }

        private static DriverExport[] ExtractDrivers(VehicleDriver[] drivers)
        {
            if (drivers == null) return null;
            var list = new DriverExport[drivers.Length];
            for (int i = 0; i < drivers.Length; i++)
            {
                list[i] = new DriverExport
                {
                    DriverName = drivers[i].driverName,
                    NpcName = drivers[i].npcName,
                };
            }
            return list;
        }

        private static RagdollThresholdExport ExtractRagdollThreshold(VehicleOverrideRagdollThreshold t)
        {
            if (t == null) return null;
            return new RagdollThresholdExport
            {
                MinComponent = t.MinComponent,
                MaxComponent = t.MaxComponent,
                ThresholdMult = t.ThresholdMult,
            };
        }

        #endregion

        #region CarVariations Extraction

        private static CarVariationsExport ExtractCarVariations(CVehicleModelInfoVariation_418053801 cv)
        {
            var export = new CarVariationsExport
            {
                LightSettings = cv.lightSettings,
                SirenSettings = cv.sirenSettings,
            };

            if (cv.colors != null)
            {
                export.Colors = new ColorVariationExport[cv.colors.Length];
                for (int i = 0; i < cv.colors.Length; i++)
                {
                    export.Colors[i] = new ColorVariationExport
                    {
                        Indices = cv.colors[i].indices,
                        Liveries = cv.colors[i].liveries,
                    };
                }
            }

            if (cv.kits != null)
            {
                export.Kits = new string[cv.kits.Length];
                for (int i = 0; i < cv.kits.Length; i++)
                    export.Kits[i] = cv.kits[i].ToString();
            }

            if (cv.windowsWithExposedEdges != null)
            {
                export.WindowsWithExposedEdges = new string[cv.windowsWithExposedEdges.Length];
                for (int i = 0; i < cv.windowsWithExposedEdges.Length; i++)
                    export.WindowsWithExposedEdges[i] = cv.windowsWithExposedEdges[i].ToString();
            }

            if (cv.plateProbabilities?.Probabilities != null)
            {
                var probs = cv.plateProbabilities.Probabilities;
                export.PlateProbabilities = new PlateProbabilityExport[probs.Length];
                for (int i = 0; i < probs.Length; i++)
                {
                    export.PlateProbabilities[i] = new PlateProbabilityExport
                    {
                        Name = probs[i].Name.ToString(),
                        Value = probs[i].Value,
                    };
                }
            }

            return export;
        }

        #endregion

        #region Fragment Header Extraction

        private static FragmentHeaderExport ExtractFragmentHeader(FragType frag)
        {
            return new FragmentHeaderExport
            {
                Name = frag.Name,
                BoundingSphereCenter = Vec3(frag.BoundingSphereCenter),
                BoundingSphereRadius = frag.BoundingSphereRadius,
                GravityFactor = frag.GravityFactor,
                BuoyancyFactor = frag.BuoyancyFactor,
            };
        }

        #endregion

        #region Light Extraction

        private static LightExport ExtractLight(LightAttributes la)
        {
            return new LightExport
            {
                Position = Vec3(la.Position),
                Direction = Vec3(la.Direction),
                Tangent = Vec3(la.Tangent),
                ColorR = la.ColorR,
                ColorG = la.ColorG,
                ColorB = la.ColorB,
                Flashiness = la.Flashiness,
                Intensity = la.Intensity,
                Flags = la.Flags,
                BoneId = la.BoneId,
                Type = la.Type.ToString(),
                GroupId = la.GroupId,
                TimeFlags = la.TimeFlags,
                Falloff = la.Falloff,
                FalloffExponent = la.FalloffExponent,
                CullingPlaneNormal = Vec3(la.CullingPlaneNormal),
                CullingPlaneOffset = la.CullingPlaneOffset,
                ShadowBlur = la.ShadowBlur,
                VolumeIntensity = la.VolumeIntensity,
                VolumeSizeScale = la.VolumeSizeScale,
                VolumeOuterColorR = la.VolumeOuterColorR,
                VolumeOuterColorG = la.VolumeOuterColorG,
                VolumeOuterColorB = la.VolumeOuterColorB,
                LightHash = la.LightHash,
                VolumeOuterIntensity = la.VolumeOuterIntensity,
                CoronaSize = la.CoronaSize,
                VolumeOuterExponent = la.VolumeOuterExponent,
                LightFadeDistance = la.LightFadeDistance,
                ShadowFadeDistance = la.ShadowFadeDistance,
                SpecularFadeDistance = la.SpecularFadeDistance,
                VolumetricFadeDistance = la.VolumetricFadeDistance,
                ShadowNearClip = la.ShadowNearClip,
                CoronaIntensity = la.CoronaIntensity,
                CoronaZBias = la.CoronaZBias,
                ConeInnerAngle = la.ConeInnerAngle,
                ConeOuterAngle = la.ConeOuterAngle,
                Extent = Vec3(la.Extent),
                ProjectedTextureHash = la.ProjectedTextureHash.Hash == 0 ? null : "0x" + la.ProjectedTextureHash.Hash.ToString("X8"),
            };
        }

        #endregion

        #region CarCols Light Settings Extraction

        private static CarColsLightSettingsExport ExtractCarColsLights(vehicleLightSettings ls)
        {
            return new CarColsLightSettingsExport
            {
                Id = ls.id,
                Name = ls.name,
                HeadLight = ExtractVehicleLight(ls.headLight),
                TailLight = ExtractVehicleLight(ls.tailLight),
                Indicator = ExtractVehicleLight(ls.indicator),
                ReversingLight = ExtractVehicleLight(ls.reversingLight),
                HeadLightCorona = ExtractVehicleCorona(ls.headLightCorona),
                TailLightCorona = ExtractVehicleCorona(ls.tailLightCorona),
                TailLightMiddleCorona = ExtractVehicleCorona(ls.tailLightMiddleCorona),
                RearIndicatorCorona = ExtractVehicleCorona(ls.rearIndicatorCorona),
                FrontIndicatorCorona = ExtractVehicleCorona(ls.frontIndicatorCorona),
                ReversingLightCorona = ExtractVehicleCorona(ls.reversingLightCorona),
            };
        }

        private static VehicleLightExport ExtractVehicleLight(vehicleLight vl)
        {
            if (vl == null) return null;
            return new VehicleLightExport
            {
                Intensity = vl.intensity,
                FalloffMax = vl.falloffMax,
                FalloffExponent = vl.falloffExponent,
                InnerConeAngle = vl.innerConeAngle,
                OuterConeAngle = vl.outerConeAngle,
                EmmissiveBoost = vl.emmissiveBoost,
                Color = "0x" + vl.color.ToString("X8"),
                TextureName = vl.textureName.ToString(),
                MirrorTexture = vl.mirrorTexture,
            };
        }

        private static VehicleCoronaExport ExtractVehicleCorona(vehicleCorona vc)
        {
            if (vc == null) return null;
            return new VehicleCoronaExport
            {
                Size = vc.size,
                SizeFar = vc.size_far,
                Intensity = vc.intensity,
                IntensityFar = vc.intensity_far,
                Color = "0x" + vc.color.ToString("X8"),
                NumCoronas = vc.numCoronas,
                DistBetweenCoronas = vc.distBetweenCoronas,
                DistBetweenCoronasFar = vc.distBetweenCoronas_far,
                XRotation = vc.xRotation,
                YRotation = vc.yRotation,
                ZRotation = vc.zRotation,
                ZBias = vc.zBias,
                PullCoronaIn = vc.pullCoronaIn,
            };
        }

        #endregion

        #region Siren Settings Extraction

        private static SirenSettingsExport ExtractSirenSettings(sirenSettings ss)
        {
            var export = new SirenSettingsExport
            {
                Id = ss.id,
                Name = ss.name,
                TimeMultiplier = ss.timeMultiplier,
                LightFalloffMax = ss.lightFalloffMax,
                LightFalloffExponent = ss.lightFalloffExponent,
                LightInnerConeAngle = ss.lightInnerConeAngle,
                LightOuterConeAngle = ss.lightOuterConeAngle,
                LightOffset = ss.lightOffset,
                TextureName = ss.textureName.ToString(),
                SequencerBpm = ss.sequencerBpm,
                LeftHeadLight = ExtractSirenSequencer(ss.leftHeadLight),
                RightHeadLight = ExtractSirenSequencer(ss.rightHeadLight),
                LeftTailLight = ExtractSirenSequencer(ss.leftTailLight),
                RightTailLight = ExtractSirenSequencer(ss.rightTailLight),
                LeftHeadLightMultiples = ss.leftHeadLightMultiples,
                RightHeadLightMultiples = ss.rightHeadLightMultiples,
                LeftTailLightMultiples = ss.leftTailLightMultiples,
                RightTailLightMultiples = ss.rightTailLightMultiples,
                UseRealLights = ss.useRealLights,
            };

            if (ss.sirens != null)
            {
                export.Sirens = new SirenLightExport[ss.sirens.Length];
                for (int i = 0; i < ss.sirens.Length; i++)
                    export.Sirens[i] = ExtractSirenLight(ss.sirens[i]);
            }

            return export;
        }

        private static SirenSequencerExport ExtractSirenSequencer(sirenSettings_188820339 seq)
        {
            if (seq == null) return null;
            return new SirenSequencerExport { Sequencer = seq.sequencer };
        }

        private static SirenLightExport ExtractSirenLight(sirenLight sl)
        {
            if (sl == null) return null;
            return new SirenLightExport
            {
                Rotation = ExtractSirenRotation(sl.rotation),
                Flashiness = ExtractSirenRotation(sl.flashiness),
                Corona = ExtractSirenCorona(sl.corona),
                Color = "0x" + sl.color.ToString("X8"),
                Intensity = sl.intensity,
                LightGroup = sl.lightGroup,
                Rotate = sl.rotate,
                Scale = sl.scale,
                ScaleFactor = sl.scaleFactor,
                Flash = sl.flash,
                Light = sl.light,
                SpotLight = sl.spotLight,
                CastShadows = sl.castShadows,
            };
        }

        private static SirenRotationExport ExtractSirenRotation(sirenLight_1356743507 rot)
        {
            if (rot == null) return null;
            return new SirenRotationExport
            {
                Delta = rot.delta,
                Start = rot.start,
                Speed = rot.speed,
                Sequencer = rot.sequencer,
                Multiples = rot.multiples,
                Direction = rot.direction,
                SyncToBpm = rot.syncToBpm,
            };
        }

        private static SirenCoronaExport ExtractSirenCorona(sirenCorona sc)
        {
            if (sc == null) return null;
            return new SirenCoronaExport
            {
                Intensity = sc.intensity,
                Size = sc.size,
                Pull = sc.pull,
                FaceCamera = sc.faceCamera,
            };
        }

        #endregion

        #region Handling Extraction

        private static HandlingExport ExtractHandling(CHandlingDataItem h)
        {
            var export = new HandlingExport
            {
                HandlingName = h.handlingName,
                Mass = h.fMass,
                InitialDragCoeff = h.fInitialDragCoeff,
                PercentSubmerged = h.fPercentSubmerged,
                CentreOfMassOffset = new float[] { h.vecCentreOfMassOffsetX, h.vecCentreOfMassOffsetY, h.vecCentreOfMassOffsetZ },
                InertiaMultiplier = new float[] { h.vecInertiaMultiplierX, h.vecInertiaMultiplierY, h.vecInertiaMultiplierZ },
                DriveBiasFront = h.fDriveBiasFront,
                InitialDriveGears = h.nInitialDriveGears,
                InitialDriveForce = h.fInitialDriveForce,
                DriveInertia = h.fDriveInertia,
                ClutchChangeRateScaleUpShift = h.fClutchChangeRateScaleUpShift,
                ClutchChangeRateScaleDownShift = h.fClutchChangeRateScaleDownShift,
                InitialDriveMaxFlatVel = h.fInitialDriveMaxFlatVel,
                BrakeForce = h.fBrakeForce,
                BrakeBiasFront = h.fBrakeBiasFront,
                HandBrakeForce = h.fHandBrakeForce,
                SteeringLock = h.fSteeringLock,
                TractionCurveMax = h.fTractionCurveMax,
                TractionCurveMin = h.fTractionCurveMin,
                TractionCurveLateral = h.fTractionCurveLateral,
                TractionSpringDeltaMax = h.fTractionSpringDeltaMax,
                LowSpeedTractionLossMult = h.fLowSpeedTractionLossMult,
                CamberStiffness = h.fCamberStiffnesss,
                TractionBiasFront = h.fTractionBiasFront,
                TractionLossMult = h.fTractionLossMult,
                SuspensionForce = h.fSuspensionForce,
                SuspensionCompDamp = h.fSuspensionCompDamp,
                SuspensionReboundDamp = h.fSuspensionReboundDamp,
                SuspensionUpperLimit = h.fSuspensionUpperLimit,
                SuspensionLowerLimit = h.fSuspensionLowerLimit,
                SuspensionRaise = h.fSuspensionRaise,
                SuspensionBiasFront = h.fSuspensionBiasFront,
                AntiRollBarForce = h.fAntiRollBarForce,
                AntiRollBarBiasFront = h.fAntiRollBarBiasFront,
                RollCentreHeightFront = h.fRollCentreHeightFront,
                RollCentreHeightRear = h.fRollCentreHeightRear,
                CollisionDamageMult = h.fCollisionDamageMult,
                WeaponDamageMult = h.fWeaponDamageMult,
                DeformationDamageMult = h.fDeformationDamageMult,
                EngineDamageMult = h.fEngineDamageMult,
                PetrolTankVolume = h.fPetrolTankVolume,
                OilVolume = h.fOilVolume,
                SeatOffsetDistX = h.fSeatOffsetDistX,
                SeatOffsetDistY = h.fSeatOffsetDistY,
                SeatOffsetDistZ = h.fSeatOffsetDistZ,
                MonetaryValue = h.nMonetaryValue,
                ModelFlags = h.strModelFlags,
                HandlingFlags = h.strHandlingFlags,
                DamageFlags = h.strDamageFlags,
                AIHandling = h.AIHandling,
                WeaponDamageScaledToVehHealthMult = h.fWeaponDamageScaledToVehHealthMult,
                DownforceModifier = h.fDownforceModifier,
                PopUpLightRotation = h.fPopUpLightRotation,
                RocketBoostCapacity = h.fRocketBoostCapacity,
                BoostMaxSpeed = h.fBoostMaxSpeed,
            };

            if (h.SubHandlingData != null && h.SubHandlingData.Count > 0)
            {
                export.SubHandlingData = new SubHandlingExport[h.SubHandlingData.Count];
                for (int i = 0; i < h.SubHandlingData.Count; i++)
                {
                    export.SubHandlingData[i] = new SubHandlingExport
                    {
                        Type = h.SubHandlingData[i].Type,
                        Data = h.SubHandlingData[i].Values,
                    };
                }
            }

            if (h.ExtraFields != null && h.ExtraFields.Count > 0)
                export.ExtraFields = h.ExtraFields;

            return export;
        }

        #endregion

        #region Helpers

        private static float[] Vec3(Vector3 v) => new float[] { v.X, v.Y, v.Z };

        #endregion

        #region JSON Serialization

        private static void WriteGameConfig(JsonWriter jw, GameConfigExport c)
        {
            if (c == null) return;
            jw.Key("gameConfig");
            jw.BeginObject();

            // Identity
            jw.KeyValue("modelName", c.ModelName);
            jw.KeyValue("txdName", c.TxdName);
            jw.KeyValue("txdParentName", c.TxdParentName);
            jw.KeyValue("handlingId", c.HandlingId);
            jw.KeyValue("gameName", c.GameName);
            jw.KeyValue("vehicleMakeName", c.VehicleMakeName);
            // Expression/Animation
            jw.KeyValue("expressionDictName", c.ExpressionDictName);
            jw.KeyValue("expressionName", c.ExpressionName);
            jw.KeyValue("animConvRoofDictName", c.AnimConvRoofDictName);
            jw.KeyValue("animConvRoofName", c.AnimConvRoofName);
            jw.KeyValue("animConvRoofWindowsAffected", c.AnimConvRoofWindowsAffected);
            jw.KeyValue("ptfxAssetName", c.PtfxAssetName);
            jw.KeyValue("audioNameHash", c.AudioNameHash);
            jw.KeyValue("layout", c.Layout);
            jw.KeyValue("coverBoundOffsets", c.CoverBoundOffsets);
            jw.KeyValue("explosionInfo", c.ExplosionInfo);
            jw.KeyValue("scenarioLayout", c.ScenarioLayout);
            // Cameras
            jw.KeyValue("cameraName", c.CameraName);
            jw.KeyValue("aimCameraName", c.AimCameraName);
            jw.KeyValue("bonnetCameraName", c.BonnetCameraName);
            jw.KeyValue("povCameraName", c.PovCameraName);
            // IK offsets
            jw.KeyFloatArray("firstPersonDriveByIKOffset", c.FirstPersonDriveByIKOffset);
            jw.KeyFloatArray("firstPersonDriveByUnarmedIKOffset", c.FirstPersonDriveByUnarmedIKOffset);
            jw.KeyFloatArray("firstPersonProjectileDriveByIKOffset", c.FirstPersonProjectileDriveByIKOffset);
            jw.KeyFloatArray("firstPersonProjectileDriveByPassengerIKOffset", c.FirstPersonProjectileDriveByPassengerIKOffset);
            jw.KeyFloatArray("firstPersonDriveByRightPassengerIKOffset", c.FirstPersonDriveByRightPassengerIKOffset);
            jw.KeyFloatArray("firstPersonDriveByRightPassengerUnarmedIKOffset", c.FirstPersonDriveByRightPassengerUnarmedIKOffset);
            jw.KeyFloatArray("firstPersonMobilePhoneOffset", c.FirstPersonMobilePhoneOffset);
            jw.KeyFloatArray("firstPersonPassengerMobilePhoneOffset", c.FirstPersonPassengerMobilePhoneOffset);
            jw.KeyFloatArray("povCameraOffset", c.PovCameraOffset);
            jw.KeyFloatArray("povCameraVerticalAdjustmentForRollCage", c.PovCameraVerticalAdjustmentForRollCage);
            jw.KeyFloatArray("povPassengerCameraOffset", c.PovPassengerCameraOffset);
            jw.KeyFloatArray("povRearPassengerCameraOffset", c.PovRearPassengerCameraOffset);
            // VFX/View
            jw.KeyValue("vfxInfoName", c.VfxInfoName);
            jw.KeyValue("shouldUseCinematicViewMode", c.ShouldUseCinematicViewMode);
            jw.KeyValue("shouldCameraTransitionOnClimbUpDown", c.ShouldCameraTransitionOnClimbUpDown);
            jw.KeyValue("shouldCameraIgnoreExiting", c.ShouldCameraIgnoreExiting);
            jw.KeyValue("allowPretendOccupants", c.AllowPretendOccupants);
            jw.KeyValue("allowJoyriding", c.AllowJoyriding);
            jw.KeyValue("allowSundayDriving", c.AllowSundayDriving);
            jw.KeyValue("allowBodyColorMapping", c.AllowBodyColorMapping);
            // Floats
            jw.KeyValue("wheelScale", c.WheelScale);
            jw.KeyValue("wheelScaleRear", c.WheelScaleRear);
            jw.KeyValue("dirtLevelMin", c.DirtLevelMin);
            jw.KeyValue("dirtLevelMax", c.DirtLevelMax);
            jw.KeyValue("envEffScaleMin", c.EnvEffScaleMin);
            jw.KeyValue("envEffScaleMax", c.EnvEffScaleMax);
            jw.KeyValue("envEffScaleMin2", c.EnvEffScaleMin2);
            jw.KeyValue("envEffScaleMax2", c.EnvEffScaleMax2);
            jw.KeyValue("damageMapScale", c.DamageMapScale);
            jw.KeyValue("damageOffsetScale", c.DamageOffsetScale);
            jw.KeyValue("steerWheelMult", c.SteerWheelMult);
            jw.KeyValue("hdTextureDist", c.HDTextureDist);
            jw.KeyValue("minSeatHeight", c.MinSeatHeight);
            jw.KeyValue("identicalModelSpawnDistance", c.IdenticalModelSpawnDistance);
            jw.KeyValue("defaultBodyHealth", c.DefaultBodyHealth);
            jw.KeyValue("pretendOccupantsScale", c.PretendOccupantsScale);
            jw.KeyValue("visibleSpawnDistScale", c.VisibleSpawnDistScale);
            jw.KeyValue("trackerPathWidth", c.TrackerPathWidth);
            jw.KeyValue("weaponForceMult", c.WeaponForceMult);
            jw.KeyValue("frequency", c.Frequency);
            jw.KeyValue("buoyancySphereSizeScale", c.BuoyancySphereSizeScale);
            // Ints
            jw.KeyValue("maxNumOfSameColor", c.MaxNumOfSameColor);
            jw.KeyValue("maxNum", c.MaxNum);
            // Color
            jw.Key("diffuseTint");
            jw.BeginObject();
            jw.KeyValue("r", c.DiffuseTintR);
            jw.KeyValue("g", c.DiffuseTintG);
            jw.KeyValue("b", c.DiffuseTintB);
            jw.KeyValue("a", c.DiffuseTintA);
            jw.EndObject();
            // LOD
            jw.KeyFloatArray("lodDistances", c.LodDistances);
            // Classification
            jw.KeyValue("swankness", c.Swankness);
            jw.KeyValue("type", c.Type);
            jw.KeyValue("plateType", c.PlateType);
            jw.KeyValue("dashboardType", c.DashboardType);
            jw.KeyValue("vehicleClass", c.VehicleClass);
            jw.KeyValue("wheelType", c.WheelType);
            // String arrays
            jw.KeyStringArray("flags", c.Flags);
            jw.KeyStringArray("trailers", c.Trailers);
            jw.KeyStringArray("additionalTrailers", c.AdditionalTrailers);
            // Drivers
            if (c.Drivers == null)
            {
                jw.KeyValue("drivers", (string)null);
            }
            else
            {
                jw.Key("drivers");
                jw.BeginArray();
                foreach (var d in c.Drivers)
                {
                    jw.BeginObject();
                    jw.KeyValue("driverName", d.DriverName);
                    jw.KeyValue("npcName", d.NpcName);
                    jw.EndObject();
                }
                jw.EndArray();
            }
            jw.KeyStringArray("extraIncludes", c.ExtraIncludes);
            jw.KeyStringArray("doorsWithCollisionWhenClosed", c.DoorsWithCollisionWhenClosed);
            jw.KeyStringArray("driveableDoors", c.DriveableDoors);
            jw.KeyStringArray("requiredExtras", c.RequiredExtras);
            jw.KeyStringArray("rewards", c.Rewards);
            jw.KeyStringArray("cinematicPartCamera", c.CinematicPartCamera);
            jw.KeyStringArray("firstPersonDrivebyData", c.FirstPersonDrivebyData);
            // Booleans
            jw.KeyValue("bumpersNeedToCollideWithMap", c.BumpersNeedToCollideWithMap);
            jw.KeyValue("needsRopeTexture", c.NeedsRopeTexture);
            // Misc
            jw.KeyValue("nmBraceOverrideSet", c.NmBraceOverrideSet);
            jw.KeyFloatArray("buoyancySphereOffset", c.BuoyancySphereOffset);
            // Ragdoll threshold
            if (c.OverrideRagdollThreshold == null)
            {
                jw.KeyValue("pOverrideRagdollThreshold", (string)null);
            }
            else
            {
                jw.Key("pOverrideRagdollThreshold");
                jw.BeginObject();
                jw.KeyValue("minComponent", c.OverrideRagdollThreshold.MinComponent);
                jw.KeyValue("maxComponent", c.OverrideRagdollThreshold.MaxComponent);
                jw.KeyValue("thresholdMult", c.OverrideRagdollThreshold.ThresholdMult);
                jw.EndObject();
            }

            jw.EndObject();
        }

        private static void WriteCarVariations(JsonWriter jw, CarVariationsExport cv)
        {
            if (cv == null) { jw.KeyValue("carVariations", (string)null); return; }
            jw.Key("carVariations");
            jw.BeginObject();

            jw.KeyValue("lightSettings", cv.LightSettings);
            jw.KeyValue("sirenSettings", cv.SirenSettings);

            if (cv.Colors == null)
            {
                jw.KeyValue("colors", (string)null);
            }
            else
            {
                jw.Key("colors");
                jw.BeginArray();
                foreach (var c in cv.Colors)
                {
                    jw.BeginObject();
                    jw.KeyByteArray("indices", c.Indices);
                    jw.KeyBoolArray("liveries", c.Liveries);
                    jw.EndObject();
                }
                jw.EndArray();
            }

            jw.KeyStringArray("kits", cv.Kits);
            jw.KeyStringArray("windowsWithExposedEdges", cv.WindowsWithExposedEdges);

            if (cv.PlateProbabilities == null)
            {
                jw.KeyValue("plateProbabilities", (string)null);
            }
            else
            {
                jw.Key("plateProbabilities");
                jw.BeginArray();
                foreach (var p in cv.PlateProbabilities)
                {
                    jw.BeginObject();
                    jw.KeyValue("name", p.Name);
                    jw.KeyValue("value", (int)p.Value);
                    jw.EndObject();
                }
                jw.EndArray();
            }

            jw.EndObject();
        }

        private static void WriteFragmentHeader(JsonWriter jw, FragmentHeaderExport fh)
        {
            if (fh == null) return;
            jw.Key("fragmentHeader");
            jw.BeginObject();
            jw.KeyValue("name", fh.Name);
            jw.KeyFloatArray("boundingSphereCenter", fh.BoundingSphereCenter);
            jw.KeyValue("boundingSphereRadius", fh.BoundingSphereRadius);
            jw.KeyValue("gravityFactor", fh.GravityFactor);
            jw.KeyValue("buoyancyFactor", fh.BuoyancyFactor);
            jw.EndObject();
        }

        private static void WriteHandling(JsonWriter jw, HandlingExport h)
        {
            if (h == null) { jw.KeyValue("handling", (string)null); return; }
            jw.Key("handling");
            jw.BeginObject();

            jw.KeyValue("handlingName", h.HandlingName);
            // Body
            jw.KeyValue("mass", h.Mass);
            jw.KeyValue("initialDragCoeff", h.InitialDragCoeff);
            jw.KeyValue("percentSubmerged", h.PercentSubmerged);
            jw.KeyFloatArray("centreOfMassOffset", h.CentreOfMassOffset);
            jw.KeyFloatArray("inertiaMultiplier", h.InertiaMultiplier);
            // Transmission
            jw.KeyValue("driveBiasFront", h.DriveBiasFront);
            jw.KeyValue("initialDriveGears", h.InitialDriveGears);
            jw.KeyValue("initialDriveForce", h.InitialDriveForce);
            jw.KeyValue("driveInertia", h.DriveInertia);
            jw.KeyValue("clutchChangeRateScaleUpShift", h.ClutchChangeRateScaleUpShift);
            jw.KeyValue("clutchChangeRateScaleDownShift", h.ClutchChangeRateScaleDownShift);
            jw.KeyValue("initialDriveMaxFlatVel", h.InitialDriveMaxFlatVel);
            // Brakes
            jw.KeyValue("brakeForce", h.BrakeForce);
            jw.KeyValue("brakeBiasFront", h.BrakeBiasFront);
            jw.KeyValue("handBrakeForce", h.HandBrakeForce);
            // Steering
            jw.KeyValue("steeringLock", h.SteeringLock);
            // Traction
            jw.KeyValue("tractionCurveMax", h.TractionCurveMax);
            jw.KeyValue("tractionCurveMin", h.TractionCurveMin);
            jw.KeyValue("tractionCurveLateral", h.TractionCurveLateral);
            jw.KeyValue("tractionSpringDeltaMax", h.TractionSpringDeltaMax);
            jw.KeyValue("lowSpeedTractionLossMult", h.LowSpeedTractionLossMult);
            jw.KeyValue("camberStiffness", h.CamberStiffness);
            jw.KeyValue("tractionBiasFront", h.TractionBiasFront);
            jw.KeyValue("tractionLossMult", h.TractionLossMult);
            // Suspension
            jw.KeyValue("suspensionForce", h.SuspensionForce);
            jw.KeyValue("suspensionCompDamp", h.SuspensionCompDamp);
            jw.KeyValue("suspensionReboundDamp", h.SuspensionReboundDamp);
            jw.KeyValue("suspensionUpperLimit", h.SuspensionUpperLimit);
            jw.KeyValue("suspensionLowerLimit", h.SuspensionLowerLimit);
            jw.KeyValue("suspensionRaise", h.SuspensionRaise);
            jw.KeyValue("suspensionBiasFront", h.SuspensionBiasFront);
            // Anti-roll
            jw.KeyValue("antiRollBarForce", h.AntiRollBarForce);
            jw.KeyValue("antiRollBarBiasFront", h.AntiRollBarBiasFront);
            jw.KeyValue("rollCentreHeightFront", h.RollCentreHeightFront);
            jw.KeyValue("rollCentreHeightRear", h.RollCentreHeightRear);
            // Damage
            jw.KeyValue("collisionDamageMult", h.CollisionDamageMult);
            jw.KeyValue("weaponDamageMult", h.WeaponDamageMult);
            jw.KeyValue("deformationDamageMult", h.DeformationDamageMult);
            jw.KeyValue("engineDamageMult", h.EngineDamageMult);
            // Misc
            jw.KeyValue("petrolTankVolume", h.PetrolTankVolume);
            jw.KeyValue("oilVolume", h.OilVolume);
            jw.KeyValue("seatOffsetDistX", h.SeatOffsetDistX);
            jw.KeyValue("seatOffsetDistY", h.SeatOffsetDistY);
            jw.KeyValue("seatOffsetDistZ", h.SeatOffsetDistZ);
            jw.KeyValue("monetaryValue", h.MonetaryValue);
            // Flags
            jw.KeyValue("modelFlags", h.ModelFlags);
            jw.KeyValue("handlingFlags", h.HandlingFlags);
            jw.KeyValue("damageFlags", h.DamageFlags);
            // AI
            jw.KeyValue("aiHandling", h.AIHandling);
            // Newer fields
            jw.KeyValue("weaponDamageScaledToVehHealthMult", h.WeaponDamageScaledToVehHealthMult);
            jw.KeyValue("downforceModifier", h.DownforceModifier);
            jw.KeyValue("popUpLightRotation", h.PopUpLightRotation);
            jw.KeyValue("rocketBoostCapacity", h.RocketBoostCapacity);
            jw.KeyValue("boostMaxSpeed", h.BoostMaxSpeed);

            // SubHandlingData
            if (h.SubHandlingData == null)
            {
                jw.KeyValue("subHandlingData", (string)null);
            }
            else
            {
                jw.Key("subHandlingData");
                jw.BeginArray();
                foreach (var sub in h.SubHandlingData)
                {
                    jw.BeginObject();
                    jw.KeyValue("type", sub.Type);
                    jw.Key("data");
                    jw.BeginObject();
                    if (sub.Data != null)
                    {
                        foreach (var kvp in sub.Data)
                        {
                            if (kvp.Value is float fv) jw.KeyValue(kvp.Key, fv);
                            else if (kvp.Value is int iv) jw.KeyValue(kvp.Key, iv);
                            else if (kvp.Value is float[] arr) jw.KeyFloatArray(kvp.Key, arr);
                            else jw.KeyValue(kvp.Key, kvp.Value?.ToString());
                        }
                    }
                    jw.EndObject();
                    jw.EndObject();
                }
                jw.EndArray();
            }

            // Extra fields
            if (h.ExtraFields != null && h.ExtraFields.Count > 0)
            {
                jw.Key("extraFields");
                jw.BeginObject();
                foreach (var kvp in h.ExtraFields)
                {
                    jw.KeyValue(kvp.Key, kvp.Value);
                }
                jw.EndObject();
            }

            jw.EndObject();
        }

        private static void WriteLights(JsonWriter jw, LightExport[] lights)
        {
            if (lights == null) return;
            jw.Key("lights");
            jw.BeginArray();
            foreach (var la in lights)
            {
                jw.BeginObject();
                jw.KeyFloatArray("position", la.Position);
                jw.KeyFloatArray("direction", la.Direction);
                jw.KeyFloatArray("tangent", la.Tangent);
                jw.KeyValue("colorR", la.ColorR);
                jw.KeyValue("colorG", la.ColorG);
                jw.KeyValue("colorB", la.ColorB);
                jw.KeyValue("flashiness", la.Flashiness);
                jw.KeyValue("intensity", la.Intensity);
                jw.KeyValue("flags", (long)la.Flags);
                jw.KeyValue("boneId", la.BoneId);
                jw.KeyValue("type", la.Type);
                jw.KeyValue("groupId", la.GroupId);
                jw.KeyValue("timeFlags", (long)la.TimeFlags);
                jw.KeyValue("falloff", la.Falloff);
                jw.KeyValue("falloffExponent", la.FalloffExponent);
                jw.KeyFloatArray("cullingPlaneNormal", la.CullingPlaneNormal);
                jw.KeyValue("cullingPlaneOffset", la.CullingPlaneOffset);
                jw.KeyValue("shadowBlur", la.ShadowBlur);
                jw.KeyValue("volumeIntensity", la.VolumeIntensity);
                jw.KeyValue("volumeSizeScale", la.VolumeSizeScale);
                jw.KeyValue("volumeOuterColorR", la.VolumeOuterColorR);
                jw.KeyValue("volumeOuterColorG", la.VolumeOuterColorG);
                jw.KeyValue("volumeOuterColorB", la.VolumeOuterColorB);
                jw.KeyValue("lightHash", la.LightHash);
                jw.KeyValue("volumeOuterIntensity", la.VolumeOuterIntensity);
                jw.KeyValue("coronaSize", la.CoronaSize);
                jw.KeyValue("volumeOuterExponent", la.VolumeOuterExponent);
                jw.KeyValue("lightFadeDistance", la.LightFadeDistance);
                jw.KeyValue("shadowFadeDistance", la.ShadowFadeDistance);
                jw.KeyValue("specularFadeDistance", la.SpecularFadeDistance);
                jw.KeyValue("volumetricFadeDistance", la.VolumetricFadeDistance);
                jw.KeyValue("shadowNearClip", la.ShadowNearClip);
                jw.KeyValue("coronaIntensity", la.CoronaIntensity);
                jw.KeyValue("coronaZBias", la.CoronaZBias);
                jw.KeyValue("coneInnerAngle", la.ConeInnerAngle);
                jw.KeyValue("coneOuterAngle", la.ConeOuterAngle);
                jw.KeyFloatArray("extent", la.Extent);
                jw.KeyValue("projectedTextureHash", la.ProjectedTextureHash);
                jw.EndObject();
            }
            jw.EndArray();
        }

        private static void WriteCarColsLights(JsonWriter jw, CarColsLightSettingsExport cls)
        {
            if (cls == null) { jw.KeyValue("carColsLights", (string)null); return; }
            jw.Key("carColsLights");
            jw.BeginObject();
            jw.KeyValue("id", cls.Id);
            jw.KeyValue("name", cls.Name);
            WriteVehicleLight(jw, "headLight", cls.HeadLight);
            WriteVehicleLight(jw, "tailLight", cls.TailLight);
            WriteVehicleLight(jw, "indicator", cls.Indicator);
            WriteVehicleLight(jw, "reversingLight", cls.ReversingLight);
            WriteVehicleCorona(jw, "headLightCorona", cls.HeadLightCorona);
            WriteVehicleCorona(jw, "tailLightCorona", cls.TailLightCorona);
            WriteVehicleCorona(jw, "tailLightMiddleCorona", cls.TailLightMiddleCorona);
            WriteVehicleCorona(jw, "rearIndicatorCorona", cls.RearIndicatorCorona);
            WriteVehicleCorona(jw, "frontIndicatorCorona", cls.FrontIndicatorCorona);
            WriteVehicleCorona(jw, "reversingLightCorona", cls.ReversingLightCorona);
            jw.EndObject();
        }

        private static void WriteVehicleLight(JsonWriter jw, string key, VehicleLightExport vl)
        {
            if (vl == null) { jw.KeyValue(key, (string)null); return; }
            jw.Key(key);
            jw.BeginObject();
            jw.KeyValue("intensity", vl.Intensity);
            jw.KeyValue("falloffMax", vl.FalloffMax);
            jw.KeyValue("falloffExponent", vl.FalloffExponent);
            jw.KeyValue("innerConeAngle", vl.InnerConeAngle);
            jw.KeyValue("outerConeAngle", vl.OuterConeAngle);
            jw.KeyValue("emmissiveBoost", vl.EmmissiveBoost);
            jw.KeyValue("color", vl.Color);
            jw.KeyValue("textureName", vl.TextureName);
            jw.KeyValue("mirrorTexture", vl.MirrorTexture);
            jw.EndObject();
        }

        private static void WriteVehicleCorona(JsonWriter jw, string key, VehicleCoronaExport vc)
        {
            if (vc == null) { jw.KeyValue(key, (string)null); return; }
            jw.Key(key);
            jw.BeginObject();
            jw.KeyValue("size", vc.Size);
            jw.KeyValue("sizeFar", vc.SizeFar);
            jw.KeyValue("intensity", vc.Intensity);
            jw.KeyValue("intensityFar", vc.IntensityFar);
            jw.KeyValue("color", vc.Color);
            jw.KeyValue("numCoronas", vc.NumCoronas);
            jw.KeyValue("distBetweenCoronas", vc.DistBetweenCoronas);
            jw.KeyValue("distBetweenCoronasFar", vc.DistBetweenCoronasFar);
            jw.KeyValue("xRotation", vc.XRotation);
            jw.KeyValue("yRotation", vc.YRotation);
            jw.KeyValue("zRotation", vc.ZRotation);
            jw.KeyValue("zBias", vc.ZBias);
            jw.KeyValue("pullCoronaIn", vc.PullCoronaIn);
            jw.EndObject();
        }

        private static void WriteSirenSettings(JsonWriter jw, SirenSettingsExport ss)
        {
            if (ss == null) { jw.KeyValue("sirenSettings", (string)null); return; }
            jw.Key("sirenSettings");
            jw.BeginObject();
            jw.KeyValue("id", ss.Id);
            jw.KeyValue("name", ss.Name);
            jw.KeyValue("timeMultiplier", ss.TimeMultiplier);
            jw.KeyValue("lightFalloffMax", ss.LightFalloffMax);
            jw.KeyValue("lightFalloffExponent", ss.LightFalloffExponent);
            jw.KeyValue("lightInnerConeAngle", ss.LightInnerConeAngle);
            jw.KeyValue("lightOuterConeAngle", ss.LightOuterConeAngle);
            jw.KeyValue("lightOffset", ss.LightOffset);
            jw.KeyValue("textureName", ss.TextureName);
            jw.KeyValue("sequencerBpm", (int)ss.SequencerBpm);
            WriteSirenSequencer(jw, "leftHeadLight", ss.LeftHeadLight);
            WriteSirenSequencer(jw, "rightHeadLight", ss.RightHeadLight);
            WriteSirenSequencer(jw, "leftTailLight", ss.LeftTailLight);
            WriteSirenSequencer(jw, "rightTailLight", ss.RightTailLight);
            jw.KeyValue("leftHeadLightMultiples", ss.LeftHeadLightMultiples);
            jw.KeyValue("rightHeadLightMultiples", ss.RightHeadLightMultiples);
            jw.KeyValue("leftTailLightMultiples", ss.LeftTailLightMultiples);
            jw.KeyValue("rightTailLightMultiples", ss.RightTailLightMultiples);
            jw.KeyValue("useRealLights", ss.UseRealLights);

            if (ss.Sirens == null)
            {
                jw.KeyValue("sirens", (string)null);
            }
            else
            {
                jw.Key("sirens");
                jw.BeginArray();
                foreach (var sl in ss.Sirens)
                {
                    jw.BeginObject();
                    WriteSirenRotation(jw, "rotation", sl.Rotation);
                    WriteSirenRotation(jw, "flashiness", sl.Flashiness);
                    WriteSirenCorona(jw, "corona", sl.Corona);
                    jw.KeyValue("color", sl.Color);
                    jw.KeyValue("intensity", sl.Intensity);
                    jw.KeyValue("lightGroup", sl.LightGroup);
                    jw.KeyValue("rotate", sl.Rotate);
                    jw.KeyValue("scale", sl.Scale);
                    jw.KeyValue("scaleFactor", sl.ScaleFactor);
                    jw.KeyValue("flash", sl.Flash);
                    jw.KeyValue("light", sl.Light);
                    jw.KeyValue("spotLight", sl.SpotLight);
                    jw.KeyValue("castShadows", sl.CastShadows);
                    jw.EndObject();
                }
                jw.EndArray();
            }

            jw.EndObject();
        }

        private static void WriteSirenSequencer(JsonWriter jw, string key, SirenSequencerExport seq)
        {
            if (seq == null) { jw.KeyValue(key, (string)null); return; }
            jw.Key(key);
            jw.BeginObject();
            jw.KeyValue("sequencer", (long)seq.Sequencer);
            jw.EndObject();
        }

        private static void WriteSirenRotation(JsonWriter jw, string key, SirenRotationExport rot)
        {
            if (rot == null) { jw.KeyValue(key, (string)null); return; }
            jw.Key(key);
            jw.BeginObject();
            jw.KeyValue("delta", rot.Delta);
            jw.KeyValue("start", rot.Start);
            jw.KeyValue("speed", rot.Speed);
            jw.KeyValue("sequencer", (long)rot.Sequencer);
            jw.KeyValue("multiples", rot.Multiples);
            jw.KeyValue("direction", rot.Direction);
            jw.KeyValue("syncToBpm", rot.SyncToBpm);
            jw.EndObject();
        }

        private static void WriteSirenCorona(JsonWriter jw, string key, SirenCoronaExport sc)
        {
            if (sc == null) { jw.KeyValue(key, (string)null); return; }
            jw.Key(key);
            jw.BeginObject();
            jw.KeyValue("intensity", sc.Intensity);
            jw.KeyValue("size", sc.Size);
            jw.KeyValue("pull", sc.Pull);
            jw.KeyValue("faceCamera", sc.FaceCamera);
            jw.EndObject();
        }

        private static void WriteTextures(JsonWriter jw, TextureEntry[] textures)
        {
            if (textures == null) return;
            jw.Key("textures");
            jw.BeginArray();
            foreach (var t in textures)
            {
                jw.BeginObject();
                jw.KeyValue("name", t.Name);
                jw.KeyValue("width", t.Width);
                jw.KeyValue("height", t.Height);
                jw.KeyValue("format", t.Format);
                jw.KeyValue("mipLevels", t.MipLevels);
                jw.KeyValue("relativePath", t.RelativePath);
                jw.KeyValue("source", t.Source);
                jw.EndObject();
            }
            jw.EndArray();
        }

        #endregion

        #region JsonWriter

        internal class JsonWriter
        {
            private readonly StringBuilder sb = new StringBuilder();
            private readonly bool pretty;
            private int indent;
            private bool needsComma;

            public JsonWriter(bool prettyPrint)
            {
                pretty = prettyPrint;
            }

            public void BeginObject()
            {
                WriteCommaIfNeeded();
                sb.Append('{');
                indent++;
                needsComma = false;
            }

            public void EndObject()
            {
                indent--;
                NewLine();
                sb.Append('}');
                needsComma = true;
            }

            public void BeginArray()
            {
                WriteCommaIfNeeded();
                sb.Append('[');
                indent++;
                needsComma = false;
            }

            public void EndArray()
            {
                indent--;
                NewLine();
                sb.Append(']');
                needsComma = true;
            }

            public void Key(string key)
            {
                WriteCommaIfNeeded();
                NewLine();
                WriteString(key);
                sb.Append(':');
                if (pretty) sb.Append(' ');
                needsComma = false;
            }

            public void KeyValue(string key, string value)
            {
                Key(key);
                if (value == null) sb.Append("null");
                else WriteString(value);
                needsComma = true;
            }

            public void KeyValue(string key, float value)
            {
                Key(key);
                WriteFloat(value);
                needsComma = true;
            }

            public void KeyValue(string key, int value)
            {
                Key(key);
                sb.Append(value);
                needsComma = true;
            }

            public void KeyValue(string key, long value)
            {
                Key(key);
                sb.Append(value);
                needsComma = true;
            }

            public void KeyValue(string key, bool value)
            {
                Key(key);
                sb.Append(value ? "true" : "false");
                needsComma = true;
            }

            public void WriteNull()
            {
                WriteCommaIfNeeded();
                sb.Append("null");
                needsComma = true;
            }

            public void KeyStringArray(string key, string[] arr)
            {
                if (arr == null) { KeyValue(key, (string)null); return; }
                Key(key);
                sb.Append('[');
                for (int i = 0; i < arr.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    if (pretty) sb.Append(' ');
                    if (arr[i] == null) sb.Append("null");
                    else WriteString(arr[i]);
                }
                if (pretty && arr.Length > 0) sb.Append(' ');
                sb.Append(']');
                needsComma = true;
            }

            public void KeyFloatArray(string key, float[] arr)
            {
                if (arr == null) { KeyValue(key, (string)null); return; }
                Key(key);
                sb.Append('[');
                for (int i = 0; i < arr.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    if (pretty) sb.Append(' ');
                    WriteFloat(arr[i]);
                }
                if (pretty && arr.Length > 0) sb.Append(' ');
                sb.Append(']');
                needsComma = true;
            }

            public void KeyByteArray(string key, byte[] arr)
            {
                if (arr == null) { KeyValue(key, (string)null); return; }
                Key(key);
                sb.Append('[');
                for (int i = 0; i < arr.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    if (pretty) sb.Append(' ');
                    sb.Append(arr[i]);
                }
                if (pretty && arr.Length > 0) sb.Append(' ');
                sb.Append(']');
                needsComma = true;
            }

            public void KeyBoolArray(string key, bool[] arr)
            {
                if (arr == null) { KeyValue(key, (string)null); return; }
                Key(key);
                sb.Append('[');
                for (int i = 0; i < arr.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    if (pretty) sb.Append(' ');
                    sb.Append(arr[i] ? "true" : "false");
                }
                if (pretty && arr.Length > 0) sb.Append(' ');
                sb.Append(']');
                needsComma = true;
            }

            private void WriteCommaIfNeeded()
            {
                if (needsComma)
                {
                    sb.Append(',');
                    needsComma = false;
                }
            }

            private void NewLine()
            {
                if (!pretty) return;
                sb.AppendLine();
                for (int i = 0; i < indent; i++) sb.Append("  ");
            }

            private void WriteString(string s)
            {
                sb.Append('"');
                if (s != null)
                {
                    foreach (char c in s)
                    {
                        switch (c)
                        {
                            case '"': sb.Append("\\\""); break;
                            case '\\': sb.Append("\\\\"); break;
                            case '\n': sb.Append("\\n"); break;
                            case '\r': sb.Append("\\r"); break;
                            case '\t': sb.Append("\\t"); break;
                            default:
                                if (c < 0x20)
                                    sb.AppendFormat("\\u{0:x4}", (int)c);
                                else
                                    sb.Append(c);
                                break;
                        }
                    }
                }
                sb.Append('"');
            }

            private void WriteFloat(float f)
            {
                if (float.IsNaN(f)) sb.Append("null");
                else if (float.IsPositiveInfinity(f)) sb.Append("null");
                else if (float.IsNegativeInfinity(f)) sb.Append("null");
                else sb.Append(f.ToString("G9", CultureInfo.InvariantCulture));
            }

            public override string ToString() => sb.ToString();
        }

        #endregion
    }
}
