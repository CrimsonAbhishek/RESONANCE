"use strict";
let current;
function stop(link) {
  if (!link || link !== current) return;
  current = null;
  link.host?.disconnect();
  chrome.tabs.sendMessage(link.id, {stop:link.session}).catch(()=>{});
  chrome.action.setBadgeText({tabId:link.id,text:""}).catch(()=>{});
}
chrome.tabs.onRemoved.addListener(id=>{ if (id===current?.id) stop(current); });
chrome.tabs.onUpdated.addListener((id, change)=>{
  if (id===current?.id && change.status==="loading") stop(current);
});
chrome.action.onClicked.addListener(async tab=>{
  const was = current?.id;
  stop(current);
  if (was===tab.id || !/^https?:/.test(tab.url || "")) return;
  const session=crypto.randomUUID();
  const link=current={id:tab.id,session};
  function disconnected(){
    void chrome.runtime.lastError;
    if (current!==link) return;
    stop(link);
    chrome.action.setBadgeText({tabId:tab.id,text:"OFF"}).catch(()=>{});
  }
  try {
    const [result]=await chrome.scripting.executeScript({target:{tabId:tab.id},
      func:()=>confirm("Share this tab’s currently visible video captions and playback timing with RESONANCE on this PC? Only enable for content you are allowed to process. Click the extension again to stop.")});
    if (!result?.result || current!==link) return stop(link);
    link.document=result.documentId;
    link.host=chrome.runtime.connectNative("org.resonance.captionbridge");
    link.host.onDisconnect.addListener(disconnected);
    await chrome.scripting.executeScript({target:{tabId:tab.id,documentIds:[link.document]},files:["observe.js"]});
    if(current!==link)return;
    await chrome.tabs.sendMessage(tab.id,{start:session},{documentId:link.document});
  } catch { stop(link); }
});
chrome.runtime.onMessage.addListener((packet,sender)=>{
  const link=current;
  if (!link || sender.tab?.id!==link.id || sender.documentId!==link.document ||
      sender.frameId!==0 || packet.session!==link.session) return;
  if (packet.closed) return stop(link);
  const badge=packet.enabled?"CC":"ON";
  if (badge!==link.badge) {
    link.badge=badge;
    chrome.action.setBadgeText({tabId:link.id,text:badge}).catch(()=>{});
  }
  link.host.postMessage(packet);
});
