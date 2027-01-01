/**
 * Journey phases for the web frontend (same design as the Unity game):
 *   start   : at Kathmandu (Thamel) the player picks a bike, a bus or "trek only".
 *   vehicle : ride the vehicle on the road to Nayapul Trailhead. The road ends there.
 *   trek    : walk on foot from Nayapul Trailhead to Ghandruk Village.
 *   arrival : reward from the server; the valley opens for free exploration.
 */
export type JourneyPhase = 'start' | 'vehicle' | 'trek' | 'arrival';
export type JourneyVehicleChoice = 'bike' | 'bus' | 'trek';

export const JOURNEY_PLACES = {
  start: 'Kathmandu (Thamel)',
  trailhead: 'Nayapul Trailhead',
  village: 'Ghandruk Village',
} as const;

export class JourneySystem {
  public phase: JourneyPhase = 'start';
  public vehicle: JourneyVehicleChoice = 'bike';

  public get hasVehicle(): boolean {
    return this.vehicle === 'bike' || this.vehicle === 'bus';
  }

  public reset(): void {
    this.phase = 'start';
  }

  public beginVehicle(vehicle: JourneyVehicleChoice): void {
    this.vehicle = vehicle;
    this.phase = 'vehicle';
  }

  public beginTrek(vehicle?: JourneyVehicleChoice): void {
    if (vehicle) this.vehicle = vehicle;
    this.phase = 'trek';
  }

  public complete(): void {
    this.phase = 'arrival';
  }

  /** Small line above the objective in the HUD. */
  public static kicker(phase: JourneyPhase): string {
    switch (phase) {
      case 'vehicle':
        return 'PHASE 2 OF 4 · VEHICLE';
      case 'trek':
        return 'PHASE 3 OF 4 · TREKKING';
      case 'arrival':
        return 'PHASE 4 OF 4 · JOURNEY COMPLETE';
      default:
        return 'PHASE 1 OF 4 · CHOOSE YOUR JOURNEY';
    }
  }
}
