import React from "react";
import { Composition, registerRoot } from "remotion";
import { Cover } from "./Cover";
import { FPS, TOTAL } from "./cut";
import { Trailer } from "./Trailer";

registerRoot(() => (
  <>
    <Composition id="Trailer" component={Trailer} width={1920} height={1080} fps={FPS} durationInFrames={TOTAL} />
    <Composition id="Cover" component={Cover} width={1260} height={1000} fps={FPS} durationInFrames={1} />
  </>
));
