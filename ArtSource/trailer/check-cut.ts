// Is the cut of the right length and does every piece fit into its recording? Run: node check-cut.ts
import { execFileSync } from "node:child_process";
import { CUT, END, FPS, TOTAL } from "./src/cut.ts";

const wrong: string[] = [];
const length = TOTAL / FPS;
if (length < 30 || length > 60) wrong.push(`the trailer takes ${length} s, it should be 30 to 60`);
for (const c of [...CUT, END]) {
  const file = `../../Recordings/${c.shot}.mp4`;
  const has = Number(execFileSync("ffprobe", ["-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", file]).toString());
  const needs = c.from + c.seconds * ("speed" in c && c.speed ? c.speed : 1);
  if (needs > has) wrong.push(`${c.shot} has ${has} s, the cut needs ${needs}`);
}
console.log(wrong.length ? wrong.join("\n") : `OK, ${length.toFixed(1)} s`);
process.exit(wrong.length ? 1 : 0);
