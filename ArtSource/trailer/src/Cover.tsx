import React from "react";
import { AbsoluteFill, OffthreadVideo, staticFile } from "remotion";

/** The picture of the game on itch.io: read at a third of its size, so only the name and the tank. */
export const Cover: React.FC = () => (
  <AbsoluteFill style={{ background: "black", overflow: "hidden" }}>
    <OffthreadVideo muted src={staticFile("fire.mp4")} trimBefore={60} style={{ position: "absolute", height: 1000, left: -40, top: 0 }} />
    <AbsoluteFill style={{ background: "linear-gradient(rgba(8,12,16,.75), rgba(8,12,16,.1) 45%, rgba(8,12,16,.45))" }} />
    <div style={{ position: "absolute", top: 40, left: 0, right: 0, textAlign: "center", fontFamily: "Bahnschrift, sans-serif", fontWeight: 700, color: "white", textShadow: "0 4px 18px rgba(0,0,0,.8)", lineHeight: 0.95 }}>
      <div style={{ fontSize: 210, letterSpacing: 8 }}>TANK</div>
      <div style={{ fontSize: 210, color: "#ffe13b" }}>DESTROYER</div>
    </div>
  </AbsoluteFill>
);
