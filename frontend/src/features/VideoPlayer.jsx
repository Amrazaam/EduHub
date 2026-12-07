// Set up and dispose the Video.js player.
import React, { useEffect, useRef } from 'react';
import videojs from 'video.js';
import 'video.js/dist/video-js.css';
// Define video player and handle its main operations.
export function VideoPlayer({ src, type = "video/mp4", onEnded }) {
    // Keep a reference between renders.
    const host = useRef(null);
    // Keep a reference between renders.
    const ended = useRef(onEnded);
    // Run this effect after rendering when its dependencies change.
    useEffect(() => {
        ended.current = onEnded;
    }, [onEnded]);
    // Run this effect after rendering when its dependencies change.
    useEffect(() => {
        // Check the condition before continuing.
        if (!src || !host.current)
            return;
        // Video.js owns the video element, React owns the wrapper.
        const video = document.createElement('video-js');
        video.className = 'video-js vjs-big-play-centered';
        host.current.appendChild(video);
        // Prepare player.
        const player = videojs(video, { controls: true, fluid: true, preload: 'metadata', playbackRates: [0.5, 1, 1.25, 1.5, 2], sources: [{ src, type }] });
        player.on('ended', () => ended.current?.());
        // Return the result of this operation.
        return () => {
            if (!player.isDisposed())
                player.dispose();
        };
    }, [src, type]);
    // Return the result of this operation.
    return src ? <div dir="ltr" data-vjs-player>
        <div ref={host} />
    </div> : <p>لا يوجد فيديو لهذا الدرس.</p>;
}
