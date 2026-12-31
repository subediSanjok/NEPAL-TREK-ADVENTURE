using System;
using System.Collections.Generic;
using NepalTrek.Networking;

namespace NepalTrek.World
{
    [Serializable]
    public class NepalRegionInfo
    {
        public NepalRegionId Id;
        public string Name;
        public int BaseElevationMeters;
        public int PeakElevationMeters;
        public bool MotorcycleAccessible;
        public string[] KeyLocations;
        public string Description;
    }

    /// <summary>
    /// Geographic catalog for Nepal Trek Adventure's hybrid streamed regions.
    /// </summary>
    public static class NepalRegionCatalog
    {
        public static readonly IReadOnlyList<NepalRegionInfo> InitialRegions = new List<NepalRegionInfo>
        {
            new NepalRegionInfo
            {
                Id = NepalRegionId.Kathmandu,
                Name = "Kathmandu Valley",
                BaseElevationMeters = 1400,
                PeakElevationMeters = 2100,
                MotorcycleAccessible = true,
                KeyLocations = new[] { "Thamel", "Swayambhunath", "Durbar Markets", "Himalayan Moto Shops", "Hotels" },
                Description = "Vibrant capital hub for gear shopping, motorcycle rentals, and cultural exploration."
            },
            new NepalRegionInfo
            {
                Id = NepalRegionId.Pokhara,
                Name = "Pokhara & Phewa Lake",
                BaseElevationMeters = 822,
                PeakElevationMeters = 1600,
                MotorcycleAccessible = true,
                KeyLocations = new[] { "Phewa Lake", "Lakeside", "Sarangkot Road", "Adventure Shops" },
                Description = "Lakeside gateway to the Annapurna Himalayas with scenic mountain roads."
            },
            new NepalRegionInfo
            {
                Id = NepalRegionId.Annapurna,
                Name = "Annapurna Foothills",
                BaseElevationMeters = 1520,
                PeakElevationMeters = 3210,
                MotorcycleAccessible = false,
                KeyLocations = new[] { "Ghandruk", "Ghorepani", "Poon Hill", "Rhododendron Forests" },
                Description = "Classic stone-stair trekking trails through Gurung villages and sunrise viewpoints."
            },
            new NepalRegionInfo
            {
                Id = NepalRegionId.Everest,
                Name = "Everest Khumbu",
                BaseElevationMeters = 2860,
                PeakElevationMeters = 5364,
                MotorcycleAccessible = false,
                KeyLocations = new[] { "Lukla", "Namche Bazaar", "Tengboche Monastery", "Everest Base Camp" },
                Description = "High-altitude Sherpa trails demanding careful acclimatization and cold-weather gear."
            },
            new NepalRegionInfo
            {
                Id = NepalRegionId.Mustang,
                Name = "Upper & Lower Mustang",
                BaseElevationMeters = 2743,
                PeakElevationMeters = 3840,
                MotorcycleAccessible = true,
                KeyLocations = new[] { "Jomsom", "Marpha", "Kagbeni", "Lo Manthang" },
                Description = "Trans-Himalayan off-road motorcycle paradise through arid canyons and walled kingdoms."
            }
        };

        public static readonly string[] FutureExpansionRegions =
        {
            "Langtang", "Manang", "Dolpo", "Rara Lake", "Chitwan", "Kanchenjunga"
        };
    }
}
