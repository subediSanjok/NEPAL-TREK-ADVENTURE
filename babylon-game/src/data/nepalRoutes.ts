export interface ItineraryStop {
  day: number;
  name: string;
  lat: number;
  lon: number;
  elevationMeters: number;
  mode: 'Motorcycle' | 'Trek' | 'Flight + Trek' | 'Acclimatize';
  distanceKm: number;
  durationHours: string;
  highlights: string;
}

export interface NepalRoute {
  id: string;
  title: string;
  region: string;
  difficulty: 'Moderate' | 'Challenging' | 'Expedition';
  totalDays: number;
  maxElevationMeters: number;
  startLabel: string;
  endLabel: string;
  summary: string;
  stops: ItineraryStop[];
}

export interface HimalayanPeak {
  name: string;
  elevationMeters: number;
  lat: number;
  lon: number;
}

export const MAJOR_PEAKS: HimalayanPeak[] = [
  { name: 'Mt. Everest (Sagarmatha)', elevationMeters: 8849, lat: 27.9881, lon: 86.9250 },
  { name: 'Kanchenjunga', elevationMeters: 8586, lat: 27.7025, lon: 88.1475 },
  { name: 'Makalu', elevationMeters: 8485, lat: 27.8897, lon: 87.0889 },
  { name: 'Dhaulagiri I', elevationMeters: 8167, lat: 28.6983, lon: 83.4875 },
  { name: 'Manaslu', elevationMeters: 8163, lat: 28.5497, lon: 84.5597 },
  { name: 'Annapurna I', elevationMeters: 8091, lat: 28.5961, lon: 83.8203 },
  { name: 'Machhapuchhre (Fishtail)', elevationMeters: 6993, lat: 28.4950, lon: 83.9492 },
  { name: 'Ama Dablam', elevationMeters: 6812, lat: 27.8619, lon: 86.8611 },
];

/** Simplified real geographic border polygon of Nepal [lon, lat]. */
export const NEPAL_BORDER_COORDS: [number, number][] = [
  [80.06, 28.84], [80.47, 29.72], [80.95, 30.22], [81.55, 30.42], [82.35, 29.92],
  [83.35, 29.46], [83.92, 29.32], [84.35, 28.86], [85.01, 28.50], [85.85, 28.22],
  [86.65, 28.12], [87.22, 27.90], [87.85, 27.85], [88.18, 27.72], [88.12, 26.72],
  [87.98, 26.38], [87.22, 26.42], [86.50, 26.52], [85.55, 26.75], [84.85, 27.02],
  [83.85, 27.45], [82.85, 27.58], [81.65, 28.02], [80.85, 28.48], [80.15, 28.82],
  [80.06, 28.84],
];

export const NEPAL_ROUTES: NepalRoute[] = [
  {
    id: 'annapurna-ride-trek',
    title: 'Pokhara & Annapurna Ride + Trek',
    region: 'Kathmandu → Pokhara → Annapurna',
    difficulty: 'Moderate',
    totalDays: 7,
    maxElevationMeters: 3210,
    startLabel: 'Kathmandu (Thamel · 1,400 m)',
    endLabel: 'Poon Hill & Ghandruk (3,210 m)',
    summary: 'Ride the scenic Prithvi Highway to Pokhara Phewa Lake, then trek stone stairs through rhododendron forests to Poon Hill sunrise and Gurung village Ghandruk.',
    stops: [
      { day: 1, name: 'Kathmandu (Thamel) — START', lat: 27.7172, lon: 85.3240, elevationMeters: 1400, mode: 'Motorcycle', distanceKm: 0, durationHours: 'Start Hub', highlights: 'Gear check, Himalayan 450 pickup, and departure west along the Trishuli River.' },
      { day: 2, name: 'Pokhara (Phewa Lakeside)', lat: 28.2096, lon: 83.9856, elevationMeters: 822, mode: 'Motorcycle', distanceKm: 200, durationHours: '6–7 hrs', highlights: 'Lakeside sunset views of Machhapuchhre (Fishtail) and mountain adventure shops.' },
      { day: 3, name: 'Nayapul → Tikhedhunga', lat: 28.3489, lon: 83.7438, elevationMeters: 1540, mode: 'Trek', distanceKm: 42, durationHours: '4–5 hrs', highlights: 'Ride to Nayapul trailhead, park motorcycle, and begin trekking beside Modi Khola.' },
      { day: 4, name: 'Ghorepani Village', lat: 28.4025, lon: 83.6994, elevationMeters: 2874, mode: 'Trek', distanceKm: 12, durationHours: '6 hrs', highlights: 'Climb 3,300 stone steps through Ulleri and blooming red Lali Gurans rhododendron woods.' },
      { day: 5, name: 'Poon Hill Sunrise — PEAK', lat: 28.4002, lon: 83.6894, elevationMeters: 3210, mode: 'Trek', distanceKm: 4, durationHours: '2 hrs', highlights: 'Panoramic 360° golden sunrise over Dhaulagiri (8,167 m) and Annapurna I (8,091 m).' },
      { day: 6, name: 'Ghandruk Gurung Village', lat: 28.3767, lon: 83.8092, elevationMeters: 1940, mode: 'Trek', distanceKm: 14, durationHours: '5 hrs', highlights: 'Traditional slate-roof Gurung village, teahouses, monastery, and mountain hospitality.' },
      { day: 7, name: 'Pokhara Lakeside — FINISH', lat: 28.2140, lon: 83.9580, elevationMeters: 822, mode: 'Motorcycle', distanceKm: 55, durationHours: '4 hrs', highlights: 'Descend to Kimche/Nayapul and ride back to Phewa Lake to complete the circuit.' },
    ],
  },
  {
    id: 'everest-base-camp',
    title: 'Everest Base Camp Classic Trek',
    region: 'Kathmandu → Khumbu → Everest',
    difficulty: 'Challenging',
    totalDays: 10,
    maxElevationMeters: 5364,
    startLabel: 'Kathmandu (1,400 m) / Lukla (2,860 m)',
    endLabel: 'Everest Base Camp (5,364 m)',
    summary: 'Follow the legendary Sherpa trail past suspension bridges, Namche Bazaar, Tengboche Monastery, and the Khumbu Glacier to the foot of Mount Everest.',
    stops: [
      { day: 1, name: 'Kathmandu — START', lat: 27.7172, lon: 85.3240, elevationMeters: 1400, mode: 'Flight + Trek', distanceKm: 0, durationHours: 'Start Hub', highlights: 'Expedition briefing, permits, and scenic mountain flight to Tenzing-Hillary Airport.' },
      { day: 2, name: 'Lukla → Phakding', lat: 27.6869, lon: 86.7314, elevationMeters: 2860, mode: 'Trek', distanceKm: 8, durationHours: '3–4 hrs', highlights: 'Cross Dudh Koshi River suspension bridges lined with Tibetan prayer flags.' },
      { day: 3, name: 'Namche Bazaar', lat: 27.8069, lon: 86.7140, elevationMeters: 3440, mode: 'Trek', distanceKm: 11, durationHours: '6 hrs', highlights: 'Steep climb past Hillary Suspension Bridge to the vibrant Sherpa capital.' },
      { day: 4, name: 'Namche Acclimatization Day', lat: 27.8165, lon: 86.7210, elevationMeters: 3880, mode: 'Acclimatize', distanceKm: 5, durationHours: '3 hrs', highlights: 'Hike to Everest View Hotel for first clear views of Everest, Lhotse, and Ama Dablam.' },
      { day: 5, name: 'Tengboche Monastery', lat: 27.8364, lon: 86.7639, elevationMeters: 3867, mode: 'Trek', distanceKm: 10, durationHours: '5 hrs', highlights: 'Historic Buddhist monastery perched on a ridge beneath Ama Dablam.' },
      { day: 6, name: 'Dingboche Valley', lat: 27.8925, lon: 86.8315, elevationMeters: 4410, mode: 'Trek', distanceKm: 11, durationHours: '5–6 hrs', highlights: 'High-altitude stone-walled fields and dramatic Imja Valley peaks.' },
      { day: 8, name: 'Lobuche High Camp', lat: 27.9483, lon: 86.8103, elevationMeters: 4940, mode: 'Trek', distanceKm: 8, durationHours: '5 hrs', highlights: 'Climb Thukla Pass memorial ridge alongside the lateral moraine of Khumbu Glacier.' },
      { day: 10, name: 'Everest Base Camp — FINISH', lat: 28.0026, lon: 86.8528, elevationMeters: 5364, mode: 'Trek', distanceKm: 12, durationHours: '6–7 hrs', highlights: 'Stand beside the Khumbu Icefall at the foot of the highest mountain on Earth!' },
    ],
  },
  {
    id: 'upper-mustang-moto',
    title: 'Upper Mustang Motorcycle Expedition',
    region: 'Pokhara → Jomsom → Lo Manthang',
    difficulty: 'Expedition',
    totalDays: 8,
    maxElevationMeters: 3840,
    startLabel: 'Pokhara Lakeside (822 m)',
    endLabel: 'Lo Manthang Walled City (3,840 m)',
    summary: 'Epic trans-Himalayan adventure motorcycle ride through the world’s deepest Kali Gandaki Gorge, apple orchards of Marpha, sacred Muktinath, and ancient Lo Manthang.',
    stops: [
      { day: 1, name: 'Pokhara Lakeside — START', lat: 28.2096, lon: 83.9856, elevationMeters: 822, mode: 'Motorcycle', distanceKm: 0, durationHours: 'Start Hub', highlights: 'Fuel up the Himalayan 450, pack panniers, and head north toward Beni.' },
      { day: 2, name: 'Tatopani Hot Springs', lat: 28.4981, lon: 83.6525, elevationMeters: 1190, mode: 'Motorcycle', distanceKm: 105, durationHours: '5 hrs', highlights: 'Cliffside gravel roads and natural riverside geothermal hot springs.' },
      { day: 3, name: 'Marpha & Jomsom', lat: 28.7806, lon: 83.7231, elevationMeters: 2743, mode: 'Motorcycle', distanceKm: 65, durationHours: '4–5 hrs', highlights: 'Whitewashed stone alleys of Marpha apple village and windswept Kali Gandaki riverbed.' },
      { day: 4, name: 'Kagbeni & Muktinath Temple', lat: 28.8167, lon: 83.8712, elevationMeters: 3800, mode: 'Motorcycle', distanceKm: 28, durationHours: '2–3 hrs', highlights: 'Gateway to Upper Mustang and sacred 108-water-spout Himalayan pilgrimage shrine.' },
      { day: 6, name: 'Ghami & Tsarang Red Cliffs', lat: 29.0642, lon: 83.9631, elevationMeters: 3560, mode: 'Motorcycle', distanceKm: 52, durationHours: '5 hrs', highlights: 'High mountain passes above 3,800 m and ancient red-ochre canyon monasteries.' },
      { day: 8, name: 'Lo Manthang — FINISH', lat: 29.1833, lon: 83.9583, elevationMeters: 3840, mode: 'Motorcycle', distanceKm: 26, durationHours: '2–3 hrs', highlights: 'Arrive at the medieval walled capital of the former Kingdom of Lo.' },
    ],
  },
];
