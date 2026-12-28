// Каталог известных 2.4 ГГц ресиверов и кабелей (VID, PID, семейство протокола, название).
// Фактические идентификаторы и названия собраны из открытых источников; код чтения — оригинальный.
using System;
using System.Collections.Generic;

namespace WirelessCharge
{
    public sealed class CatalogEntry
    {
        public ushort Vid, Pid;
        public string Family;
        public string Name;
        public bool Cable;
        public DeviceKind Kind;
    }

    public static class Catalog
    {
        static readonly Dictionary<int, CatalogEntry> Map = new Dictionary<int, CatalogEntry>();
        public static readonly CatalogEntry[] All = new CatalogEntry[]
        {
            new CatalogEntry { Vid = 0x379A, Pid = 0x3904, Family = "Compx", Name = "HATOR Pulsar 3 PRO", Cable = false },
            new CatalogEntry { Vid = 0x379A, Pid = 0x3907, Family = "Compx", Name = "HATOR Pulsar 3", Cable = false },
            new CatalogEntry { Vid = 0x379A, Pid = 0x3906, Family = "Compx", Name = "HATOR Pulsar 3", Cable = false },
            new CatalogEntry { Vid = 0x379A, Pid = 0x3901, Family = "Compx", Name = "HATOR Pulsar 3 Ultra", Cable = false },
            new CatalogEntry { Vid = 0x379A, Pid = 0x3930, Family = "Compx", Name = "HATOR Pulsar 4", Cable = false },
            new CatalogEntry { Vid = 0x379A, Pid = 0x0CF0, Family = "Compx", Name = "HATOR Quasar 3", Cable = false },
            new CatalogEntry { Vid = 0x379A, Pid = 0x0CEF, Family = "Compx", Name = "HATOR Quasar 3", Cable = false },
            new CatalogEntry { Vid = 0x379A, Pid = 0x3308, Family = "Compx", Name = "HATOR Quasar 3 Ultra", Cable = false },
            new CatalogEntry { Vid = 0x379A, Pid = 0x3331, Family = "Compx", Name = "HATOR Quasar 3S PRO", Cable = false },
            new CatalogEntry { Vid = 0x379A, Pid = 0x3608, Family = "Compx", Name = "HATOR Stellar", Cable = false },
            new CatalogEntry { Vid = 0x379A, Pid = 0xA202, Family = "Compx", Name = "HELLYBERRY HM47", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1175, Family = "Compx", Name = "DAREU A950 GM", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1261, Family = "Compx", Name = "DAREU AE6 V2", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1257, Family = "Compx", Name = "DAREU AE7", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1118, Family = "Compx", Name = "DAREU A950G", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1112, Family = "Compx", Name = "DAREU A950 Pro", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1334, Family = "Compx", Name = "DAREU A950 WING", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1227, Family = "Compx", Name = "DAREU wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1156, Family = "Compx", Name = "DAREU wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1115, Family = "Compx", Name = "DAREU wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1219, Family = "Compx", Name = "DAREU wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1288, Family = "Compx", Name = "DAREU wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x260D, Pid = 0x1108, Family = "Compx", Name = "DAREU wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xD011, Family = "Compx", Name = "HECATE G2M PRO", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xD013, Family = "Compx", Name = "HECATE G5M Pro", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xD017, Family = "Compx", Name = "HECATE G5M Ultra", Cable = false },
            new CatalogEntry { Vid = 0x3738, Pid = 0x00AE, Family = "Compx", Name = "ENDORFY LIV Plus Wireless", Cable = false },
            new CatalogEntry { Vid = 0x3299, Pid = 0x00A6, Family = "Compx", Name = "ENDORFY LIV Plus Wireless", Cable = false },
            new CatalogEntry { Vid = 0x3738, Pid = 0x00B0, Family = "Compx", Name = "ENDORFY LIV Wireless", Cable = false },
            new CatalogEntry { Vid = 0x3738, Pid = 0x00B1, Family = "Compx", Name = "ENDORFY LIV Wireless", Cable = false },
            new CatalogEntry { Vid = 0x3738, Pid = 0x00B2, Family = "Compx", Name = "ENDORFY LIV Wireless", Cable = false },
            new CatalogEntry { Vid = 0x3738, Pid = 0x00BD, Family = "Evision", Name = "ENDORFY Celeris 1800", Cable = false },
            new CatalogEntry { Vid = 0x3738, Pid = 0x00C1, Family = "Evision", Name = "ENDORFY Thock V2 TKL Wireless", Cable = false },
            new CatalogEntry { Vid = 0x3738, Pid = 0x00C3, Family = "Evision", Name = "ENDORFY Thock V2 Compact Wireless", Cable = false },
            new CatalogEntry { Vid = 0x3738, Pid = 0x00C5, Family = "Evision", Name = "ENDORFY Thock V2 75% Wireless", Cable = false },
            new CatalogEntry { Vid = 0x3738, Pid = 0x00C7, Family = "Evision", Name = "ENDORFY Thock V2 Wireless", Cable = false },
            new CatalogEntry { Vid = 0x25AA, Pid = 0x400F, Family = "Compx", Name = "Philips Evnia mouse", Cable = false },
            new CatalogEntry { Vid = 0x373B, Pid = 0x11DC, Family = "Bitmouse", Name = "ATK / VXE NK mouse", Cable = false },
            new CatalogEntry { Vid = 0x373B, Pid = 0x12F5, Family = "Bitmouse", Name = "ATK / VXE wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x373B, Pid = 0x12CD, Family = "Bitmouse", Name = "ATK / VXE wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x373B, Pid = 0x11DB, Family = "Bitmouse", Name = "ATK A9 PRO MAX 2.0 NK", Cable = true },
            new CatalogEntry { Vid = 0x373B, Pid = 0x1264, Family = "Bitmouse", Name = "ATK A9 PRO MAX 2.0 NK", Cable = true },
            new CatalogEntry { Vid = 0x373B, Pid = 0x1224, Family = "Bitmouse", Name = "ATK A9 PLUS 2.0 NK", Cable = true },
            new CatalogEntry { Vid = 0x373B, Pid = 0x1263, Family = "Bitmouse", Name = "ATK A9 PLUS 2.0 NK", Cable = true },
            new CatalogEntry { Vid = 0x373B, Pid = 0x1223, Family = "Bitmouse", Name = "ATK A9 2.0 NK", Cable = true },
            new CatalogEntry { Vid = 0x373B, Pid = 0x1305, Family = "Bitmouse", Name = "ATK A9 3.0 NK", Cable = true },
            new CatalogEntry { Vid = 0x373B, Pid = 0x1312, Family = "Bitmouse", Name = "ATK PHANTOM ULTIMATE", Cable = true },
            new CatalogEntry { Vid = 0x373B, Pid = 0x12DC, Family = "Bitmouse", Name = "VXE R1 SE+", Cable = true },
            new CatalogEntry { Vid = 0x373B, Pid = 0x10F0, Family = "Holtek", Name = "ATK wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x373B, Pid = 0x112D, Family = "Holtek", Name = "ATK A9 PRO", Cable = true },
            new CatalogEntry { Vid = 0x3662, Pid = 0x2004, Family = "DriverCore", Name = "Pwnage StormBreaker", Cable = false },
            new CatalogEntry { Vid = 0x3662, Pid = 0x2006, Family = "DriverCore", Name = "Pwnage Trinity CF", Cable = false },
            new CatalogEntry { Vid = 0x2022, Pid = 0x2865, Family = "DriverCore", Name = "ThundeRobot ML903", Cable = false },
            new CatalogEntry { Vid = 0x2022, Pid = 0x2869, Family = "DriverCore", Name = "ThundeRobot ML903", Cable = false },
            new CatalogEntry { Vid = 0x2022, Pid = 0x2867, Family = "DriverCore", Name = "ThundeRobot ML903", Cable = true },
            new CatalogEntry { Vid = 0x2023, Pid = 0xF024, Family = "DriverCore", Name = "MCHOSE AX5", Cable = false },
            new CatalogEntry { Vid = 0x2023, Pid = 0xF006, Family = "DriverCore", Name = "Darmoshark 4K dock mouse", Cable = false },
            new CatalogEntry { Vid = 0x2023, Pid = 0xF038, Family = "DriverCore", Name = "Noir M2 Pro", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x0728, Family = "Launcher", Name = "WAIZOWL OGM 8K", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x07A0, Family = "Launcher", Name = "WAIZOWL OGM V2", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x07A3, Family = "Launcher", Name = "WAIZOWL OGM Cloud XS", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x0805, Family = "Launcher", Name = "Darmoshark M3 ULTRA", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x0801, Family = "Launcher", Name = "Darmoshark wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x073A, Family = "Launcher", Name = "Darmoshark M3 PRO MAX", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x073E, Family = "Launcher", Name = "Darmoshark M3 Micro Pro", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x0809, Family = "Launcher", Name = "Darmoshark M3 Micro V2", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x0746, Family = "Launcher", Name = "Orbital Pathfinder", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x080C, Family = "Launcher", Name = "Orbital Pathfinder 1A", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x0810, Family = "Launcher", Name = "Beast One Pro", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x074E, Family = "Launcher", Name = "HM420", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x0724, Family = "Launcher", Name = "Lethal Gaming Gear LA-1", Cable = false },
            new CatalogEntry { Vid = 0x1915, Pid = 0x3301, Family = "Launcher", Name = "TRIAINA 8K", Cable = false },
            new CatalogEntry { Vid = 0x7768, Pid = 0x642C, Family = "Icarus", Name = "Inphic IN9 SLE", Cable = false },
            new CatalogEntry { Vid = 0x248A, Pid = 0xFF41, Family = "Telink", Name = "Acer OMR404", Cable = false },
            new CatalogEntry { Vid = 0x248A, Pid = 0xFF43, Family = "Telink", Name = "ARDOR GAMING Fury Plus", Cable = false },
            new CatalogEntry { Vid = 0x248A, Pid = 0xFF4B, Family = "Telink", Name = "RAKK Kaptan", Cable = false },
            new CatalogEntry { Vid = 0x258A, Pid = 0x002E, Family = "Sinowealth", Name = "HATOR Pulsar", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x5048, Family = "Iqunix", Name = "IQUNIX keyboard", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x5152, Family = "Evision", Name = "Akko wireless keyboard", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x50BD, Family = "Evision", Name = "FL ESPORTS CMK NX108", Cable = false },
            new CatalogEntry { Vid = 0x388D, Pid = 0x0025, Family = "Evision", Name = "Lofree Hyzen 67", Cable = false },
            new CatalogEntry { Vid = 0x3783, Pid = 0x9001, Family = "Evision", Name = "Varmilo wireless keyboard", Cable = false },
            new CatalogEntry { Vid = 0x3233, Pid = 0x0018, Family = "Evision", Name = "Ducky One X", Cable = false },
            new CatalogEntry { Vid = 0x3233, Pid = 0x001A, Family = "Evision", Name = "Ducky One X", Cable = false },
            new CatalogEntry { Vid = 0x3233, Pid = 0x001C, Family = "Evision", Name = "Ducky One X Mini", Cable = false },
            new CatalogEntry { Vid = 0x379A, Pid = 0x0903, Family = "Evision", Name = "HATOR Icefall Mecha TKL", Cable = false },
            new CatalogEntry { Vid = 0x17EF, Pid = 0x614B, Family = "Evision", Name = "Lenovo Legion K7", Cable = false },
            new CatalogEntry { Vid = 0x17EF, Pid = 0x61A2, Family = "Evision", Name = "Lenovo XiaoXin K5 Pro", Cable = false },
            new CatalogEntry { Vid = 0x2717, Pid = 0x50A9, Family = "Evision", Name = "Xiaomi MK71 Pro", Cable = false },
            new CatalogEntry { Vid = 0x24AE, Pid = 0x407B, Family = "Evision", Name = "Rapoo V500PRO", Cable = false },
            new CatalogEntry { Vid = 0x276D, Pid = 0x1101, Family = "Raigor", Name = "HyeKu keyboard", Cable = false },
            new CatalogEntry { Vid = 0x276D, Pid = 0x3507, Family = "Raigor", Name = "HP Engineer 1", Cable = false },
            new CatalogEntry { Vid = 0x276D, Pid = 0x2068, Family = "Raigor", Name = "Vandrox Rush", Cable = false },
            new CatalogEntry { Vid = 0x276D, Pid = 0x1902, Family = "Raigor", Name = "Rexus QZ10", Cable = false },
            new CatalogEntry { Vid = 0x09DA, Pid = 0x0025, Family = "Raigor", Name = "A4Tech wireless device", Cable = false },
            new CatalogEntry { Vid = 0x2B89, Pid = 0x0043, Family = "Raigor", Name = "UGREEN wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x2B89, Pid = 0x6209, Family = "Raigor", Name = "UGREEN MU006", Cable = false },
            new CatalogEntry { Vid = 0x2B89, Pid = 0x0912, Family = "Raigor", Name = "UGREEN wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x2B89, Pid = 0x6206, Family = "Raigor", Name = "UGREEN wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x03F0, Pid = 0x6341, Family = "Raigor", Name = "HP 330 combo", Cable = false },
            new CatalogEntry { Vid = 0x03F0, Pid = 0x6241, Family = "Raigor", Name = "HP 150 Wireless Mouse", Cable = false },
            new CatalogEntry { Vid = 0x03F0, Pid = 0x0066, Family = "Raigor", Name = "HP M290", Cable = false },
            new CatalogEntry { Vid = 0x145F, Pid = 0x0326, Family = "Raigor", Name = "Trust GXT 929 HELOX", Cable = false },
            new CatalogEntry { Vid = 0x145F, Pid = 0x0343, Family = "Raigor", Name = "Trust VAIYA Keyboard", Cable = false },
            new CatalogEntry { Vid = 0x17EF, Pid = 0x6242, Family = "Raigor", Name = "Lenovo KN210", Cable = false },
            new CatalogEntry { Vid = 0x046A, Pid = 0xC124, Family = "Raigor", Name = "CHERRY MW 2300", Cable = false },
            new CatalogEntry { Vid = 0x056E, Pid = 0x10AD, Family = "Raigor", Name = "ELECOM Silent Keyboard", Cable = false },
            new CatalogEntry { Vid = 0x056E, Pid = 0x01C8, Family = "Raigor", Name = "ELECOM Precisionist", Cable = false },
            new CatalogEntry { Vid = 0x3285, Pid = 0x0F04, Family = "Raigor", Name = "Nacon GM-190", Cable = false },
            new CatalogEntry { Vid = 0x3044, Pid = 0xEAC6, Family = "Raigor", Name = "MIIIW wireless device", Cable = false },
            new CatalogEntry { Vid = 0x2717, Pid = 0x5023, Family = "Raigor", Name = "Xiaomi wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x339B, Pid = 0x4702, Family = "Raigor", Name = "HONOR wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x12D1, Pid = 0x10DD, Family = "Icarus", Name = "HUAWEI Mouse GT", Cable = false },
            new CatalogEntry { Vid = 0x12D1, Pid = 0x10DB, Family = "Icarus", Name = "HUAWEI Mouse CD28S", Cable = false },
            new CatalogEntry { Vid = 0x12D1, Pid = 0x10E5, Family = "Icarus", Name = "HUAWEI wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x12D1, Pid = 0x10E3, Family = "Icarus", Name = "HUAWEI Mouse HH26K", Cable = false },
            new CatalogEntry { Vid = 0x25AA, Pid = 0x2012, Family = "Yjx", Name = "Philips Evnia mouse", Cable = false },
            new CatalogEntry { Vid = 0x25AA, Pid = 0x2010, Family = "Yjx", Name = "Philips Evnia mouse", Cable = false },
            new CatalogEntry { Vid = 0x04E8, Pid = 0x7021, Family = "Yjx", Name = "Armaggeddon GMK-100", Cable = false },
            new CatalogEntry { Vid = 0xA8A6, Pid = 0x3353, Family = "Yjx", Name = "Firewing K81", Cable = false },
            new CatalogEntry { Vid = 0xA8A4, Pid = 0x2266, Family = "Yjx", Name = "AJAZZ wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x1209, Pid = 0x3A88, Family = "Yjx", Name = "EXX 8K mouse", Cable = false },
            new CatalogEntry { Vid = 0x1209, Pid = 0x5A87, Family = "Yjx", Name = "EWEADN 8K mouse", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x706E, Family = "EvisionMouse", Name = "HECATE G3M PRO", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x706B, Family = "EvisionMouse", Name = "HECATE G3M PRO", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x7065, Family = "EvisionMouse", Name = "HECATE G3M PRO", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x7063, Family = "EvisionMouse", Name = "HECATE G4M PRO", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x7067, Family = "EvisionMouse", Name = "HECATE G4K", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xD00B, Family = "EvisionMouse", Name = "HECATE G5M Pro", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xD00F, Family = "EvisionMouse", Name = "HECATE RX01", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x225B, Family = "EvisionMouse", Name = "Delux wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x228A, Family = "EvisionMouse", Name = "Delux M700 PRO+", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x2260, Family = "EvisionMouse", Name = "Delux wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x2284, Family = "EvisionMouse", Name = "L8 Max", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x225F, Family = "EvisionMouse", Name = "L8 Max", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x2298, Family = "EvisionMouse", Name = "Kondor SG7", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x22B5, Family = "EvisionMouse", Name = "CB Umbra", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x22AF, Family = "EvisionMouse", Name = "F18 wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x2275, Family = "EvisionMouse", Name = "AJAZZ AJ199 PRO", Cable = false },
            new CatalogEntry { Vid = 0x17EF, Pid = 0x6197, Family = "EvisionMouse", Name = "Lenovo Legion M410", Cable = false },
            new CatalogEntry { Vid = 0x17EF, Pid = 0x6198, Family = "EvisionMouse", Name = "Lenovo Legion M410", Cable = false },
            new CatalogEntry { Vid = 0x17EF, Pid = 0x627F, Family = "EvisionMouse", Name = "Lenovo Legion M220", Cable = false },
            new CatalogEntry { Vid = 0x3879, Pid = 0x1110, Family = "EvisionMouse", Name = "WALLHACK M-001", Cable = false },
            new CatalogEntry { Vid = 0x258A, Pid = 0x009A, Family = "Sinowealth", Name = "Lenovo Legion M500", Cable = false },
            new CatalogEntry { Vid = 0x35AB, Pid = 0x0004, Family = "DriverCore", Name = "Higround wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x35AB, Pid = 0x0005, Family = "DriverCore", Name = "Higround wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x3842, Pid = 0x2402, Family = "DriverCore", Name = "EVGA X20", Cable = false },
            new CatalogEntry { Vid = 0x17EF, Pid = 0x617E, Family = "Sinowealth", Name = "Lenovo Legion M5", Cable = false },
            new CatalogEntry { Vid = 0x17EF, Pid = 0x618B, Family = "Sinowealth", Name = "Lenovo Legion M5 Pro", Cable = false },
            new CatalogEntry { Vid = 0x17EF, Pid = 0x6166, Family = "Sinowealth", Name = "Lenovo Legion M7", Cable = false },
            new CatalogEntry { Vid = 0x0D8C, Pid = 0x0343, Family = "Blk", Name = "MCHOSE V9 PRO", Cable = false },
            new CatalogEntry { Vid = 0x0D8C, Pid = 0x05C7, Family = "Blk", Name = "MCHOSE G9 PRO", Cable = false },
            new CatalogEntry { Vid = 0x38EE, Pid = 0x0024, Family = "EvisionMouse", Name = "Akko wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x22BA, Family = "EvisionMouse", Name = "AULA X9 Pro", Cable = false },
            new CatalogEntry { Vid = 0x320F, Pid = 0x22B6, Family = "EvisionMouse", Name = "AULA X9 Ultra", Cable = false },
            new CatalogEntry { Vid = 0x36A7, Pid = 0xA887, Family = "EvisionMouse", Name = "WLMouse wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x38EE, Pid = 0x000D, Family = "EvisionMouse", Name = "Akko wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x3662, Pid = 0x0002, Family = "EvisionMouse", Name = "Wireless gaming mouse", Cable = false },
            new CatalogEntry { Vid = 0x0D8C, Pid = 0x033B, Family = "Blk", Name = "Lunacy Louder", Cable = false },
            new CatalogEntry { Vid = 0x0D8C, Pid = 0x0331, Family = "Blk", Name = "XIBERIA S21GS PRO", Cable = false },
            new CatalogEntry { Vid = 0x0D8C, Pid = 0x0347, Family = "Blk", Name = "XIBERIA K03S Wireless 7.1", Cable = false },
            new CatalogEntry { Vid = 0x0D8C, Pid = 0x0379, Family = "Blk", Name = "Graphite 2 Pro", Cable = false },
            new CatalogEntry { Vid = 0x2B0D, Pid = 0x0168, Family = "Blk", Name = "Lomz Clear W", Cable = false },
            new CatalogEntry { Vid = 0x3299, Pid = 0x2725, Family = "Blk", Name = "Crave Pro Wireless", Cable = false },
            new CatalogEntry { Vid = 0x1B1C, Pid = 0x2A13, Family = "Blk", Name = "Corsair HS35 v3 Wireless", Cable = false },
            new CatalogEntry { Vid = 0x10D6, Pid = 0x0019, Family = "Blk", Name = "VXE V1", Cable = false },
            new CatalogEntry { Vid = 0x38A6, Pid = 0x0020, Family = "Blk", Name = "AULA A8", Cable = false },
            new CatalogEntry { Vid = 0x38A6, Pid = 0x0002, Family = "Blk", Name = "AULA A7", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xF016, Family = "Xiberia", Name = "XIBERIA K03S", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xF001, Family = "Xiberia", Name = "XIBERIA T10 Wireless", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xF002, Family = "Xiberia", Name = "XIBERIA K06S Wireless", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xF008, Family = "Xiberia", Name = "crociris T7", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xF009, Family = "Xiberia", Name = "crociris T7 GT", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xF027, Family = "Xiberia", Name = "XIBERIA K03S V2 PRO", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xC004, Family = "Xiberia", Name = "XIBERIA DM01 MAX", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xC006, Family = "Xiberia", Name = "XIBERIA WG600S", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xC007, Family = "Xiberia", Name = "XIBERIA WG800", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xC009, Family = "Xiberia", Name = "XIBERIA K03S", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xC010, Family = "Xiberia", Name = "XIBERIA K03S", Cable = false },
            new CatalogEntry { Vid = 0x36F9, Pid = 0xD009, Family = "Xiberia", Name = "XIBERIA WG550", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xA008, Family = "Hecate", Name = "HECATE G5 Wireless", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xA226, Family = "Hecate", Name = "HECATE G3 Max Wireless", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xA22B, Family = "Hecate", Name = "HECATE G3 Max", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xA22D, Family = "Hecate", Name = "HECATE G4 Max", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xA239, Family = "Hecate", Name = "HECATE G2 Max Wireless", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xA213, Family = "Hecate", Name = "HECATE AIR 3", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xA217, Family = "Hecate", Name = "HECATE GX03 Ultra", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xA220, Family = "Hecate", Name = "HECATE G3 Wireless", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xA221, Family = "Hecate", Name = "HECATE GX05 Master", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xA228, Family = "Hecate", Name = "HECATE G5 Max", Cable = false },
            new CatalogEntry { Vid = 0x35BB, Pid = 0xA250, Family = "Hecate", Name = "HECATE SX50", Cable = false },
            new CatalogEntry { Vid = 0x369B, Pid = 0x0014, Family = "NearLink", Name = "L8 Max 8K", Cable = false },
            new CatalogEntry { Vid = 0x369B, Pid = 0x0023, Family = "NearLink", Name = "Thunderobot ML903", Cable = false },
            new CatalogEntry { Vid = 0x369B, Pid = 0x0044, Family = "NearLink", Name = "L8 Max", Cable = false },
            new CatalogEntry { Vid = 0x369B, Pid = 0x0144, Family = "NearLink", Name = "L8 Max", Cable = false },
            new CatalogEntry { Vid = 0x369B, Pid = 0x00B3, Family = "NearLink", Name = "Metapanda P1", Cable = false },
            new CatalogEntry { Vid = 0x369B, Pid = 0x0184, Family = "NearLink", Name = "IQUNIX Q101 MS", Cable = false },
            new CatalogEntry { Vid = 0x369B, Pid = 0x0304, Family = "NearLink", Name = "BlackShark mouse", Cable = false },
            new CatalogEntry { Vid = 0x363C, Pid = 0xED00, Family = "NearLink", Name = "AJAZZ wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x363C, Pid = 0xFF93, Family = "NearLink", Name = "G04 Air", Cable = false },
            new CatalogEntry { Vid = 0x363C, Pid = 0xFF99, Family = "NearLink", Name = "G03 Pro 8K", Cable = false },
            new CatalogEntry { Vid = 0x363C, Pid = 0xFF9B, Family = "NearLink", Name = "G04 Pro 8K", Cable = false },
            new CatalogEntry { Vid = 0x363C, Pid = 0xFF9D, Family = "NearLink", Name = "G04 Ultra 8K", Cable = false },
            new CatalogEntry { Vid = 0x363C, Pid = 0xFF9F, Family = "NearLink", Name = "G03 Ultra 8K", Cable = false },
            new CatalogEntry { Vid = 0x24AE, Pid = 0x186A, Family = "NearLink", Name = "Rapoo NearLink mouse", Cable = false },
            new CatalogEntry { Vid = 0x12D1, Pid = 0x10D8, Family = "NearLink", Name = "HUAWEI Mouse CD26-R", Cable = false },
            new CatalogEntry { Vid = 0x3973, Pid = 0x0213, Family = "NearLink", Name = "X7s Pro Max", Cable = false },
            new CatalogEntry { Vid = 0xA8A9, Pid = 0x2222, Family = "NearLink", Name = "AJAZZ wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x046A, Pid = 0x01D3, Family = "NearLink", Name = "CHERRY M50 Wireless", Cable = false },
            new CatalogEntry { Vid = 0x3770, Pid = 0x0300, Family = "Compx", Name = "Hitscan 8K mouse", Cable = false },
            new CatalogEntry { Vid = 0x373B, Pid = 0x129E, Family = "Bitmouse", Name = "ATK ZERO+", Cable = false },
            new CatalogEntry { Vid = 0x046A, Pid = 0x0133, Family = "Holtek", Name = "CHERRY MW 5500", Cable = false },
            new CatalogEntry { Vid = 0x0DB0, Pid = 0xE52E, Family = "Launcher", Name = "MSI VERSA WIRELESS MLG", Cable = false },
            new CatalogEntry { Vid = 0x145F, Pid = 0x0320, Family = "Sinowealth", Name = "Trust REDEX V2", Cable = false },
            new CatalogEntry { Vid = 0x12D1, Pid = 0x10D1, Family = "EvisionMouse", Name = "HUAWEI Mouse CD26 SE", Cable = false },
            new CatalogEntry { Vid = 0x38EE, Pid = 0x0028, Family = "EvisionMouse", Name = "Akko 8K wireless mouse", Cable = false },
            new CatalogEntry { Vid = 0x0DB0, Pid = 0xCBE2, Family = "SemicoMouse", Name = "MSI VERSA 300 WIRELESS", Cable = false },
            new CatalogEntry { Vid = 0x17EF, Pid = 0x61E7, Family = "SemicoMouse", Name = "Lenovo MK9 Pro", Cable = false },
        };

        static Catalog()
        {
            foreach (CatalogEntry e in All)
            {
                e.Kind = KindForFamily(e.Family);
                Map[((int)e.Vid << 16) | e.Pid] = e;
            }
        }

        public static CatalogEntry Find(ushort vid, ushort pid)
        {
            CatalogEntry e;
            return Map.TryGetValue(((int)vid << 16) | pid, out e) ? e : null;
        }

        public static bool IsKnown(ushort vid, ushort pid, string family)
        {
            CatalogEntry e = Find(vid, pid);
            return e != null && e.Family == family;
        }

        static DeviceKind KindForFamily(string f)
        {
            switch (f)
            {
                case "Semico": case "SemicoMouse": case "Evision": case "Iqunix": return DeviceKind.Keyboard;
                case "Blk": case "Xiberia": case "Race": case "Hecate": return DeviceKind.Headset;
                case "Holtek": return DeviceKind.Keyboard;
                default: return DeviceKind.Mouse;
            }
        }
    }
}
