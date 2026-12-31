export const GAME_CONFIG = {
  worldSize: 440,
  terrainSubdivisions: 160, // Detailed yet mobile-friendly
  maxMountainHeight: 108,
  baseAltitudeMeters: 1420,
  altitudeMetersPerUnit: 12,
  waterLevelY: 7.0,

  // Key Landmarks (world XZ)
  lakeCenter: { x: -46, z: -28, radius: 54 },
  villageCenter: { x: 24, z: -22, flatRadius: 26 },
  monasteryPoint: { x: 64, z: 74 },
  summitPassPoint: { x: -32, z: 124 },
  lakesidePierPoint: { x: -2, z: -28 },
  spawnPoint: { x: 16, z: -30 },
  bikeSpawnPoint: { x: 22, z: -34 },

  // Player locomotion
  walkSpeed: 5.8,
  sprintSpeed: 10.2,
  jumpSpeed: 8.6,
  gravity: 24,
  maxClimbSlope: 1.05,

  // Motorcycle
  bikeMaxSpeed: 24, // ~86 km/h display
  bikeAccel: 16,
  bikeBrake: 26,
  bikeMaxFuel: 15,

  maxPixelRatio: 1.75,
} as const;
