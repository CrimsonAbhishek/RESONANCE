(() => {
  if(globalThis.resonanceInstalled)return;
  globalThis.resonanceInstalled=true;
  let stop;
  chrome.runtime.onMessage.addListener(msg=>{
    if (msg.stop) {stop?.(msg.stop);return;}
    if(!msg.start)return;
    stop?.();
    const session=msg.start;
    let sequence=0,media,key="",generation=0,blocked=false,events,active=true;
    const send=payload=>chrome.runtime.sendMessage({session,...payload}).catch(()=>stop(session));
    const read=(event)=>{
      if(!active)return;
      const videos=[...document.querySelectorAll("video,audio")].filter(v=>v.isConnected&&v.readyState>0);
      const v=videos.find(v=>!v.paused&&!v.ended) || videos.find(v=>v===media) || videos[0];
      const identity=location.href+"|"+(v?.currentSrc||"");
      if(media!==v || identity!==key || event?.type==="loadedmetadata"){
        events?.abort();events=new AbortController();generation++;media=v;key=identity;blocked=false;
        const watch=(obj,names)=>names.split(" ").forEach(n=>obj.addEventListener(n,read,{signal:events.signal}));
        if(v){
          watch(v,"play playing waiting stalled seeking seeked pause ended ratechange loadedmetadata emptied");
          watch(v.textTracks,"change addtrack removetrack");
          for(const track of v.textTracks)watch(track,"cuechange");
        }
      }
      if(!v || v.mediaKeys || v.ended || !Number.isFinite(v.currentTime)){
        if(sequence>0){stop(session);send({closed:true});}
        return;
      }
      if(event?.type==="waiting")blocked=true;
      if(event?.type==="playing" || event?.type==="seeked")blocked=false;
      const track=[...v.textTracks].find(t=>t.mode==="showing" && ["subtitles","captions"].includes(t.kind));
      const at=v.currentTime;
      const cues=[...(track?.activeCues||[])].filter(c=>c.startTime<=at&&at<c.endTime).slice(0,8).map(c=>({
        text:(c.getCueAsHTML?.().textContent||c.text||"").trim().slice(0,1600),start:c.startTime,end:Number.isFinite(c.endTime)?c.endTime:null
      }));
      // Never send the URL, cookies, hidden tracks, future cues or page contents.
      send({sequence:++sequence,generation,sent:Date.now(),title:(navigator.mediaSession?.metadata?.title||document.title).slice(0,400),
        at, duration:Number.isFinite(v.duration)?v.duration:0,rate:v.playbackRate,paused:v.paused,waiting:blocked||v.readyState<3,
        seeking:v.seeking||event?.type==="seeked",enabled:!!track,language:(track?.language||"").slice(0,32),cues});
    };
    const timer=setInterval(read,450);
    stop=id=>{if(id&&id!==session)return;active=false;clearInterval(timer);events?.abort();stop=null;};
    addEventListener("pagehide",()=>{if(active){stop(session);send({closed:true});}},{once:true});
    read();
  });
})();
