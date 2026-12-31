export const GAME_CONFIG = {
  worldSize: 360,
  terrainSubdivisions: 140, // Mobile-optimized vertex density (~20k verts)
  maxMountainHeight: 92,
  baseAltitudeMeters: 1420,
  altitudeMetersPerUnit: 12,
  waterLevelY: 6.5,

  // Village & Lake coordinates (world space)
  lakeCenter: { x: -34, z: -22, radius: 44 },
  villageCenter: { x: 26, z: -18, flatRadius: 24 },
  spawnPoint: { x: 18, z: -28 },

  // Player locomotion
  walkSpeed: 5.5,
  sprintSpeed: 9.8,
  jumpSpeed: 8.5,
  gravity: 24,
  maxClimbSlope: 1.05,

  // Mobile rendering budget
  maxPixelRatio: 1.5,
} as const;
