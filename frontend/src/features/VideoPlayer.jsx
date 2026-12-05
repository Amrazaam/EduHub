import React, {useEffect, useRef} from 'react';
import videojs from 'video.js';
import 'video.js/dist/video-js.css';

export function VideoPlayer({src, type = "video/mp4", onEnded}) {
  const host = useRef(null);
  const ended = useRef(onEnded);
  useEffect(() => { ended.current = onEnded; }, [onEnded]);
  useEffect(() => {
    if (!src || !host.current) return;
    // Video.js owns the video element, React owns the wrapper.
    const video = document.createElement('video-js');
    video.className = 'video-js vjs-big-play-centered';
    host.current.appendChild(video);
    const player = videojs(video, {controls:true, fluid:true, preload:'metadata', playbackRates:[0.5,1,1.25,1.5,2], sources:[{src, type}]});
    player.on('ended', () => ended.current?.());
    return () => { if (!player.isDisposed()) player.dispose(); };
  }, [src, type]);
  return src ? <div dir="ltr" data-vjs-player><div ref={host}/></div> : <p>لا يوجد فيديو لهذا الدرس.</p>;
}
