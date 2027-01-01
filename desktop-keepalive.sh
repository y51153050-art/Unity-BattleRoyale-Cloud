#!/usr/bin/env bash
# =====================================================================
# Unity-BattleRoyale-Cloud : desktop keep-alive watchdog
# Checks every 15 seconds that Xvfb, XFCE, x11vnc and websockify are
# alive and restarts the stack if anything died.
# Start with:  setsid nohup bash desktop-keepalive.sh >/tmp/desktop-keepalive.log 2>&1 &
# Stop with:   pkill -f desktop-keepalive
# =====================================================================
cd "$(dirname "$0")"
log() { echo "[$(date '+%H:%M:%S')] $*" >> /tmp/desktop-keepalive.log; }
log "keepalive started (pid $$)"
while true; do
  ok=1
  pgrep -x Xvfb >/dev/null 2>&1 || ok=0
  pgrep -x x11vnc >/dev/null 2>&1 || ok=0
  pgrep -f "websockify" >/dev/null 2>&1 || ok=0
  pgrep -x xfce4-session >/dev/null 2>&1 || ok=0
  if [ "$ok" = "0" ]; then
    log "stack incomplete -> restarting"
    bash ./start-desktop.sh >> /tmp/desktop-keepalive.log 2>&1
    log "restart done"
  fi
  sleep 15
done
