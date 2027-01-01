#!/usr/bin/env bash
# =====================================================================
# Unity-BattleRoyale-Cloud : (re)start the cloud desktop stack
#   - Xvfb virtual screen :1  at 1024x600x16  (low bandwidth)
#   - XFCE4 desktop session
#   - x11vnc (localhost only, no password)
#   - websockify + noVNC on port 6080
#   - optionally Unity Hub  (pass:  start-desktop.sh --hub)
# Safe to run again at any time; old instances are stopped first.
# =====================================================================
set -uo pipefail
export DISPLAY=:1
SCREEN="${SCREEN:-1024x600x16}"

stop_stack() {
  pkill -f "/usr/bin/websockify" 2>/dev/null || true
  pkill -f "websockify --web" 2>/dev/null || true
  pkill -x x11vnc     2>/dev/null || true
  pkill -x xfce4-session 2>/dev/null || true
  pkill -f "startxfce4" 2>/dev/null || true
  pkill -x Xvfb       2>/dev/null || true
  sleep 1
  sudo rm -f /tmp/.X1-lock /tmp/.X11-unix/X1 2>/dev/null || true
}

start_stack() {
  # virtual 1024x600 16-bit display
  setsid nohup Xvfb :1 -screen 0 "$SCREEN" -ac -noreset > /tmp/xvfb.log 2>&1 < /dev/null &
  for _ in $(seq 1 40); do [ -e /tmp/.X11-unix/X1 ] && break; sleep 0.25; done
  sleep 0.5

  # XFCE4 session
  setsid nohup env DISPLAY=:1 startxfce4 > /tmp/xfce.log 2>&1 < /dev/null &
  sleep 3

  # VNC server (no -ncache: keeps the framebuffer exactly 1024x600 so noVNC scales cleanly)
  setsid nohup x11vnc -display :1 -nopw -listen localhost -xkb -forever > /tmp/x11vnc.log 2>&1 < /dev/null &
  sleep 2

  # noVNC web socket bridge on port 6080
  setsid nohup websockify --web=/usr/share/novnc/ 6080 localhost:5900 > /tmp/websockify.log 2>&1 < /dev/null &
  sleep 2
}

status() {
  echo "--- status ---"
  for p in Xvfb x11vnc xfce4-session; do
    if pgrep -x "$p" > /dev/null 2>&1; then echo "$p: running (pid $(pgrep -x "$p" | tr '\n' ' '))"; else echo "$p: NOT running"; fi
  done
  if pgrep -f "websockify" > /dev/null 2>&1; then echo "websockify: running (pid $(pgrep -f websockify | tr '\n' ' '))"; else echo "websockify: NOT running"; fi
  echo "XFCE startxfce4: $(pgrep -f startxfce4 >/dev/null 2>&1 && echo running || echo 'not running')"
  echo "port 6080 listening: $(ss -ltn 2>/dev/null | grep -c ':6080')"
}

stop_stack
start_stack

if [ "${1:-}" = "--hub" ]; then
  if command -v unityhub > /dev/null 2>&1; then
    setsid nohup env DISPLAY=:1 unityhub --no-sandbox > /tmp/unityhub.log 2>&1 < /dev/null &
    sleep 3
    echo "Unity Hub launched (pid $(pgrep -f 'unityhub' | head -n1))"
  else
    echo "unityhub binary not found"
  fi
fi

status
echo "=== DESKTOP_READY ==="
