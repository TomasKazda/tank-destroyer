/** The whole cut: which part of which recording, how long and what is written over it. Times are seconds. */
export type Clip = {
  shot: string;
  from: number;
  seconds: number;
  speed?: number;
  volume?: number;
  title?: string;
  small?: string;
  /** The controls of the game fill the bottom corners, so the title goes higher. */
  overControls?: boolean;
  /** Between the heading and the money of the workshop, the only free place there. */
  onTop?: boolean;
};

export const FPS = 60;

/** The music beats every half second from 0.55 s and strikes every 8 s, the cuts and the explosions sit on it. */
export const MUSIC = { file: "music.mp3", volume: 0.6 };

export const CUT: Clip[] = [
  { shot: "fire", from: 1.1, seconds: 1.9 },
  { shot: "boom", from: 2.1, seconds: 2.7 },
  { shot: "drive", from: 1.6, seconds: 3.95, volume: 1.8, title: "One tank. Three roles." },
  { shot: "roles", from: 1.0, seconds: 3.0, volume: 1.4, title: "Drive.", overControls: true }, // 8.55, strike
  { shot: "roles", from: 5.07, seconds: 5.1, title: "Aim.", overControls: true },
  { shot: "roles", from: 10.3, seconds: 6.0, title: "Command.", small: "The computer plays the rest of your crew", overControls: true }, // 16.65, strike
  { shot: "armour", from: 0.44, seconds: 3.3, title: "Armour matters." }, // hit at 23.6
  { shot: "repair", from: 1.2, seconds: 2.3, overControls: true },
  { shot: "repair", from: 19.2, seconds: 2.3, overControls: true },
  { shot: "workshop", from: 0.9, seconds: 4.05, speed: 1.65, volume: 1.6, title: "Upgrade your tank.", onTop: true },
  { shot: "site", from: 3.2, seconds: 2.05, title: "Three missions.", small: "Find and destroy" },
  { shot: "bridge", from: 4.6, seconds: 2.0, volume: 1.8, title: "Three missions.", small: "Hold the bridge" },
  { shot: "pursuit", from: 2.15, seconds: 2.0, title: "Three missions.", small: "Pursuit" },
];

/** The last picture carries the name of the game. It starts at 40.65, its lines come on the beats. */
export const END = { shot: "end", from: 0.5, seconds: 6.5, volume: 1.5, name: "TANK DESTROYER", call: "Free download for Windows", callAt: 1.95, credit: "Made with Claude Code", creditAt: 3.9 };

export const frames = (seconds: number) => Math.round(seconds * FPS);
export const TOTAL = [...CUT, END].reduce((sum, c) => sum + frames(c.seconds), 0);
