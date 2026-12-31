import React from "react";
import { AbsoluteFill, Audio, interpolate, OffthreadVideo, Sequence, staticFile, useCurrentFrame } from "remotion";
import { Clip, CUT, END, FPS, frames, MUSIC, TOTAL } from "./cut";

const FONT = "Bahnschrift, 'Arial Narrow', sans-serif";
const ACCENT = "#ffe13b"; // the yellow of the game

const clamp = { extrapolateLeft: "clamp", extrapolateRight: "clamp" } as const;

const Picture: React.FC<Pick<Clip, "shot" | "from" | "seconds" | "speed" | "volume">> = ({ shot, from, seconds, speed = 1, volume = 1 }) => {
  const last = frames(seconds);
  return (
    <OffthreadVideo
      src={staticFile(`${shot}.mp4`)}
      trimBefore={frames(from)}
      playbackRate={speed}
      // Short ramps, otherwise every cut clicks.
      volume={(f) => volume * interpolate(f, [0, 4, last - 5, last], [0, 1, 1, 0], clamp)}
    />
  );
};

const Title: React.FC<{ clip: Clip; again: boolean }> = ({ clip, again }) => {
  const frame = useCurrentFrame();
  const last = frames(clip.seconds);
  const come = again ? 1 : interpolate(frame, [6, 20], [0, 1], clamp);
  const go = interpolate(frame, [last - 10, last - 2], [1, 0], clamp);
  return (
    <div
      style={{
        position: "absolute", left: 0, right: 0, ...(clip.onTop ? { top: 12 } : { bottom: clip.overControls ? 330 : 110 }), textAlign: "center", fontFamily: FONT, color: "white",
        opacity: come * (again ? 1 : go), transform: `translateY(${(1 - come) * 24}px)`, textShadow: "0 3px 14px rgba(0,0,0,.85), 0 0 3px rgba(0,0,0,.9)",
      }}
    >
      <div style={{ fontSize: clip.onTop ? 92 : 118, fontWeight: 700, lineHeight: 1.05 }}>{clip.title}</div>
      {clip.small ? <div style={{ fontSize: 56, fontWeight: 600, color: ACCENT, marginTop: 8 }}>{clip.small}</div> : null}
    </div>
  );
};

const EndCard: React.FC = () => {
  const frame = useCurrentFrame();
  const show = (at: number) => interpolate(frame, [at, at + 12], [0, 1], clamp);
  const dark = interpolate(frame, [frames(END.seconds) - 30, frames(END.seconds) - 1], [0, 1], clamp);
  return (
    <AbsoluteFill>
      <Picture shot={END.shot} from={END.from} seconds={END.seconds} volume={END.volume} />
      <AbsoluteFill style={{ background: "linear-gradient(rgba(8,12,16,.72), rgba(8,12,16,.25) 60%, rgba(8,12,16,.5))", opacity: show(0) }} />
      <AbsoluteFill style={{ fontFamily: FONT, color: "white", textAlign: "center", textShadow: "0 4px 18px rgba(0,0,0,.7)" }}>
        <div style={{ marginTop: 150, fontSize: 190, fontWeight: 700, letterSpacing: 6, opacity: show(0), transform: `scale(${1.06 - 0.06 * show(0)})` }}>{END.name}</div>
        <div style={{ fontSize: 74, fontWeight: 600, color: ACCENT, opacity: show(frames(END.callAt)) }}>{END.call}</div>
        <div style={{ position: "absolute", bottom: 48, left: 0, right: 0, fontSize: 34, opacity: show(frames(END.creditAt)) * 0.9 }}>{END.credit}</div>
      </AbsoluteFill>
      <AbsoluteFill style={{ background: "black", opacity: dark }} />
    </AbsoluteFill>
  );
};

export const Trailer: React.FC = () => {
  let at = 0;
  return (
    <AbsoluteFill style={{ background: "black" }}>
      <Audio src={staticFile(MUSIC.file)} volume={(f) => MUSIC.volume * interpolate(f, [TOTAL - 45, TOTAL - 1], [1, 0], clamp)} />
      {CUT.map((clip, i) => {
        const from = at;
        at += frames(clip.seconds);
        return (
          <Sequence key={i} from={from} durationInFrames={frames(clip.seconds)} premountFor={FPS}>
            <Picture {...clip} />
            {clip.title ? <Title clip={clip} again={i > 0 && CUT[i - 1].title === clip.title} /> : null}
          </Sequence>
        );
      })}
      <Sequence from={at} durationInFrames={frames(END.seconds)} premountFor={FPS}>
        <EndCard />
      </Sequence>
    </AbsoluteFill>
  );
};
