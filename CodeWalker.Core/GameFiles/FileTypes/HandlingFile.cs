using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using CodeWalker.Utils;

namespace CodeWalker.GameFiles
{
    public class HandlingFile : GameFile, PackedFile
    {
        public PsoFile Pso { get; set; }
        public string Xml { get; set; }
        public List<CHandlingDataItem> HandlingItems { get; set; }

        public HandlingFile() : base(null, GameFileType.Handling) { }
        public HandlingFile(RpfFileEntry entry) : base(entry, GameFileType.Handling) { }

        public void Load(byte[] data, RpfFileEntry entry)
        {
            RpfFileEntry = entry;
            Name = entry.Name;
            FilePath = Name;

            MemoryStream ms = new MemoryStream(data);
            if (PsoFile.IsPSO(ms))
            {
                Pso = new PsoFile();
                Pso.Load(data);
                Xml = PsoXml.GetXml(Pso);
            }
            else
            {
                Xml = TextUtil.GetUTF8Text(data);
            }

            HandlingItems = new List<CHandlingDataItem>();

            if (!string.IsNullOrEmpty(Xml))
            {
                try
                {
                    XmlDocument xdoc = new XmlDocument();
                    xdoc.LoadXml(Xml);

                    var items = xdoc.SelectNodes("CHandlingDataMgr/HandlingData/Item");
                    if (items != null)
                    {
                        foreach (XmlNode item in items)
                        {
                            var typeAttr = item.Attributes?["type"]?.Value;
                            if (typeAttr == "CHandlingData")
                            {
                                HandlingItems.Add(new CHandlingDataItem(item));
                            }
                        }
                    }
                }
                catch (Exception)
                {
                }
            }

            Loaded = true;
        }
    }

    public class CHandlingDataItem
    {
        // Identity
        public string handlingName;
        // Body
        public float fMass;
        public float fInitialDragCoeff;
        public float fPercentSubmerged;
        public float vecCentreOfMassOffsetX, vecCentreOfMassOffsetY, vecCentreOfMassOffsetZ;
        public float vecInertiaMultiplierX, vecInertiaMultiplierY, vecInertiaMultiplierZ;
        // Transmission
        public float fDriveBiasFront;
        public int nInitialDriveGears;
        public float fInitialDriveForce;
        public float fDriveInertia;
        public float fClutchChangeRateScaleUpShift;
        public float fClutchChangeRateScaleDownShift;
        public float fInitialDriveMaxFlatVel;
        // Brakes
        public float fBrakeForce;
        public float fBrakeBiasFront;
        public float fHandBrakeForce;
        // Steering
        public float fSteeringLock;
        // Traction
        public float fTractionCurveMax;
        public float fTractionCurveMin;
        public float fTractionCurveLateral;
        public float fTractionSpringDeltaMax;
        public float fLowSpeedTractionLossMult;
        public float fCamberStiffnesss;
        public float fTractionBiasFront;
        public float fTractionLossMult;
        // Suspension
        public float fSuspensionForce;
        public float fSuspensionCompDamp;
        public float fSuspensionReboundDamp;
        public float fSuspensionUpperLimit;
        public float fSuspensionLowerLimit;
        public float fSuspensionRaise;
        public float fSuspensionBiasFront;
        // Anti-roll
        public float fAntiRollBarForce;
        public float fAntiRollBarBiasFront;
        public float fRollCentreHeightFront;
        public float fRollCentreHeightRear;
        // Damage
        public float fCollisionDamageMult;
        public float fWeaponDamageMult;
        public float fDeformationDamageMult;
        public float fEngineDamageMult;
        // Misc
        public float fPetrolTankVolume;
        public float fOilVolume;
        public float fSeatOffsetDistX;
        public float fSeatOffsetDistY;
        public float fSeatOffsetDistZ;
        public int nMonetaryValue;
        // Flags
        public string strModelFlags;
        public string strHandlingFlags;
        public string strDamageFlags;
        // AI
        public string AIHandling;
        // Newer fields
        public float fWeaponDamageScaledToVehHealthMult;
        public float fDownforceModifier;
        public float fPopUpLightRotation;
        public float fRocketBoostCapacity;
        public float fBoostMaxSpeed;
        // SubHandlingData
        public List<CSubHandlingDataItem> SubHandlingData;
        // Extra fields not covered by strong typing
        public Dictionary<string, string> ExtraFields;

        private static readonly HashSet<string> KnownFields = new HashSet<string>
        {
            "handlingName", "fMass", "fInitialDragCoeff", "fPercentSubmerged",
            "vecCentreOfMassOffset", "vecInertiaMultiplier",
            "fDriveBiasFront", "nInitialDriveGears", "fInitialDriveForce", "fDriveInertia",
            "fClutchChangeRateScaleUpShift", "fClutchChangeRateScaleDownShift", "fInitialDriveMaxFlatVel",
            "fBrakeForce", "fBrakeBiasFront", "fHandBrakeForce",
            "fSteeringLock",
            "fTractionCurveMax", "fTractionCurveMin", "fTractionCurveLateral", "fTractionSpringDeltaMax",
            "fLowSpeedTractionLossMult", "fCamberStiffnesss", "fTractionBiasFront", "fTractionLossMult",
            "fSuspensionForce", "fSuspensionCompDamp", "fSuspensionReboundDamp",
            "fSuspensionUpperLimit", "fSuspensionLowerLimit", "fSuspensionRaise", "fSuspensionBiasFront",
            "fAntiRollBarForce", "fAntiRollBarBiasFront", "fRollCentreHeightFront", "fRollCentreHeightRear",
            "fCollisionDamageMult", "fWeaponDamageMult", "fDeformationDamageMult", "fEngineDamageMult",
            "fPetrolTankVolume", "fOilVolume",
            "fSeatOffsetDistX", "fSeatOffsetDistY", "fSeatOffsetDistZ", "nMonetaryValue",
            "strModelFlags", "strHandlingFlags", "strDamageFlags",
            "AIHandling",
            "fWeaponDamageScaledToVehHealthMult", "fDownforceModifier",
            "fPopUpLightRotation", "fRocketBoostCapacity", "fBoostMaxSpeed",
            "SubHandlingData",
        };

        public CHandlingDataItem(XmlNode node)
        {
            // Identity
            handlingName = Xml.GetChildInnerText(node, "handlingName");
            // Body
            fMass = Xml.GetChildFloatAttribute(node, "fMass");
            fInitialDragCoeff = Xml.GetChildFloatAttribute(node, "fInitialDragCoeff");
            fPercentSubmerged = Xml.GetChildFloatAttribute(node, "fPercentSubmerged");
            var com = node.SelectSingleNode("vecCentreOfMassOffset");
            if (com != null)
            {
                vecCentreOfMassOffsetX = Xml.GetFloatAttribute(com, "x");
                vecCentreOfMassOffsetY = Xml.GetFloatAttribute(com, "y");
                vecCentreOfMassOffsetZ = Xml.GetFloatAttribute(com, "z");
            }
            var inertia = node.SelectSingleNode("vecInertiaMultiplier");
            if (inertia != null)
            {
                vecInertiaMultiplierX = Xml.GetFloatAttribute(inertia, "x");
                vecInertiaMultiplierY = Xml.GetFloatAttribute(inertia, "y");
                vecInertiaMultiplierZ = Xml.GetFloatAttribute(inertia, "z");
            }
            // Transmission
            fDriveBiasFront = Xml.GetChildFloatAttribute(node, "fDriveBiasFront");
            nInitialDriveGears = Xml.GetChildIntAttribute(node, "nInitialDriveGears");
            fInitialDriveForce = Xml.GetChildFloatAttribute(node, "fInitialDriveForce");
            fDriveInertia = Xml.GetChildFloatAttribute(node, "fDriveInertia");
            fClutchChangeRateScaleUpShift = Xml.GetChildFloatAttribute(node, "fClutchChangeRateScaleUpShift");
            fClutchChangeRateScaleDownShift = Xml.GetChildFloatAttribute(node, "fClutchChangeRateScaleDownShift");
            fInitialDriveMaxFlatVel = Xml.GetChildFloatAttribute(node, "fInitialDriveMaxFlatVel");
            // Brakes
            fBrakeForce = Xml.GetChildFloatAttribute(node, "fBrakeForce");
            fBrakeBiasFront = Xml.GetChildFloatAttribute(node, "fBrakeBiasFront");
            fHandBrakeForce = Xml.GetChildFloatAttribute(node, "fHandBrakeForce");
            // Steering
            fSteeringLock = Xml.GetChildFloatAttribute(node, "fSteeringLock");
            // Traction
            fTractionCurveMax = Xml.GetChildFloatAttribute(node, "fTractionCurveMax");
            fTractionCurveMin = Xml.GetChildFloatAttribute(node, "fTractionCurveMin");
            fTractionCurveLateral = Xml.GetChildFloatAttribute(node, "fTractionCurveLateral");
            fTractionSpringDeltaMax = Xml.GetChildFloatAttribute(node, "fTractionSpringDeltaMax");
            fLowSpeedTractionLossMult = Xml.GetChildFloatAttribute(node, "fLowSpeedTractionLossMult");
            fCamberStiffnesss = Xml.GetChildFloatAttribute(node, "fCamberStiffnesss");
            fTractionBiasFront = Xml.GetChildFloatAttribute(node, "fTractionBiasFront");
            fTractionLossMult = Xml.GetChildFloatAttribute(node, "fTractionLossMult");
            // Suspension
            fSuspensionForce = Xml.GetChildFloatAttribute(node, "fSuspensionForce");
            fSuspensionCompDamp = Xml.GetChildFloatAttribute(node, "fSuspensionCompDamp");
            fSuspensionReboundDamp = Xml.GetChildFloatAttribute(node, "fSuspensionReboundDamp");
            fSuspensionUpperLimit = Xml.GetChildFloatAttribute(node, "fSuspensionUpperLimit");
            fSuspensionLowerLimit = Xml.GetChildFloatAttribute(node, "fSuspensionLowerLimit");
            fSuspensionRaise = Xml.GetChildFloatAttribute(node, "fSuspensionRaise");
            fSuspensionBiasFront = Xml.GetChildFloatAttribute(node, "fSuspensionBiasFront");
            // Anti-roll
            fAntiRollBarForce = Xml.GetChildFloatAttribute(node, "fAntiRollBarForce");
            fAntiRollBarBiasFront = Xml.GetChildFloatAttribute(node, "fAntiRollBarBiasFront");
            fRollCentreHeightFront = Xml.GetChildFloatAttribute(node, "fRollCentreHeightFront");
            fRollCentreHeightRear = Xml.GetChildFloatAttribute(node, "fRollCentreHeightRear");
            // Damage
            fCollisionDamageMult = Xml.GetChildFloatAttribute(node, "fCollisionDamageMult");
            fWeaponDamageMult = Xml.GetChildFloatAttribute(node, "fWeaponDamageMult");
            fDeformationDamageMult = Xml.GetChildFloatAttribute(node, "fDeformationDamageMult");
            fEngineDamageMult = Xml.GetChildFloatAttribute(node, "fEngineDamageMult");
            // Misc
            fPetrolTankVolume = Xml.GetChildFloatAttribute(node, "fPetrolTankVolume");
            fOilVolume = Xml.GetChildFloatAttribute(node, "fOilVolume");
            fSeatOffsetDistX = Xml.GetChildFloatAttribute(node, "fSeatOffsetDistX");
            fSeatOffsetDistY = Xml.GetChildFloatAttribute(node, "fSeatOffsetDistY");
            fSeatOffsetDistZ = Xml.GetChildFloatAttribute(node, "fSeatOffsetDistZ");
            nMonetaryValue = Xml.GetChildIntAttribute(node, "nMonetaryValue");
            // Flags
            strModelFlags = Xml.GetChildInnerText(node, "strModelFlags");
            strHandlingFlags = Xml.GetChildInnerText(node, "strHandlingFlags");
            strDamageFlags = Xml.GetChildInnerText(node, "strDamageFlags");
            // AI
            AIHandling = Xml.GetChildInnerText(node, "AIHandling");
            // Newer fields
            fWeaponDamageScaledToVehHealthMult = Xml.GetChildFloatAttribute(node, "fWeaponDamageScaledToVehHealthMult");
            fDownforceModifier = Xml.GetChildFloatAttribute(node, "fDownforceModifier");
            fPopUpLightRotation = Xml.GetChildFloatAttribute(node, "fPopUpLightRotation");
            fRocketBoostCapacity = Xml.GetChildFloatAttribute(node, "fRocketBoostCapacity");
            fBoostMaxSpeed = Xml.GetChildFloatAttribute(node, "fBoostMaxSpeed");

            // SubHandlingData
            SubHandlingData = new List<CSubHandlingDataItem>();
            var subNode = node.SelectSingleNode("SubHandlingData");
            if (subNode != null)
            {
                foreach (XmlNode child in subNode.ChildNodes)
                {
                    if (child.NodeType != XmlNodeType.Element) continue;
                    var typeAttr = child.Attributes?["type"]?.Value;
                    if (!string.IsNullOrEmpty(typeAttr) && typeAttr != "NULL")
                    {
                        SubHandlingData.Add(new CSubHandlingDataItem(child));
                    }
                }
            }

            // Extra fields fallback
            ExtraFields = new Dictionary<string, string>();
            foreach (XmlNode child in node.ChildNodes)
            {
                if (child.NodeType != XmlNodeType.Element) continue;
                if (KnownFields.Contains(child.Name)) continue;
                var val = child.Attributes?["value"]?.Value ?? child.InnerText;
                if (!string.IsNullOrEmpty(val))
                {
                    ExtraFields[child.Name] = val;
                }
            }
        }
    }

    public class CSubHandlingDataItem
    {
        public string Type { get; set; }
        public Dictionary<string, object> Values { get; set; }

        public CSubHandlingDataItem(XmlNode node)
        {
            Type = node.Attributes?["type"]?.Value;
            Values = new Dictionary<string, object>();
            foreach (XmlNode child in node.ChildNodes)
            {
                if (child.NodeType != XmlNodeType.Element) continue;

                var valAttr = child.Attributes?["value"]?.Value;
                if (valAttr != null)
                {
                    if (int.TryParse(valAttr, out int iv))
                        Values[child.Name] = iv;
                    else if (float.TryParse(valAttr, NumberStyles.Float, CultureInfo.InvariantCulture, out float fv))
                        Values[child.Name] = fv;
                    else
                        Values[child.Name] = valAttr;
                }
                else if (child.Attributes?["x"] != null)
                {
                    float x = Xml.GetFloatAttribute(child, "x");
                    float y = Xml.GetFloatAttribute(child, "y");
                    float z = Xml.GetFloatAttribute(child, "z");
                    Values[child.Name] = new float[] { x, y, z };
                }
                else if (!string.IsNullOrEmpty(child.InnerText))
                {
                    Values[child.Name] = child.InnerText;
                }
            }
        }
    }
}
