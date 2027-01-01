#!/usr/bin/env bash
# =====================================================================
# Unity-BattleRoyale-Cloud : Codespace bootstrap
# Installs a light XFCE desktop + noVNC + Unity Hub inside the cloud
# Codespace and starts a 1024x600 virtual screen on port 6080.
# Nothing is installed on the local computer.
# =====================================================================
set -uo pipefail
export DEBIAN_FRONTEND=noninteractive
APT="sudo DEBIAN_FRONTEND=noninteractive DEBCONF_NONINTERACTIVE_SEEN=true apt-get -o Dpkg::Options::=--force-confdef -o Dpkg::Options::=--force-confold"

echo "=== [0/6] preseed debconf + repair any interrupted dpkg state ==="
printf '%s\n' \
  "keyboard-configuration keyboard-configuration/modelcode string pc105" \
  "keyboard-configuration keyboard-configuration/layoutcode string us" \
  "keyboard-configuration keyboard-configuration/variantcode string" \
  "keyboard-configuration keyboard-configuration/xkb-keymap select us" \
  "keyboard-configuration keyboard-configuration/store_defaults_in_debconf_db boolean true" \
  "console-setup console-setup/charmap47 select UTF-8" \
  "tzdata tzdata/Areas select Etc" \
  "tzdata tzdata/Zones/Etc select UTC" \
  | sudo debconf-set-selections
sudo DEBIAN_FRONTEND=noninteractive dpkg --configure -a

echo "=== [0b/6] sync repo + move C# scripts into GameScripts/ ==="
cd "$(dirname "$0")"
git pull --ff-only 2>/dev/null || true
mkdir -p GameScripts
for f in PlayerController.cs MapGenerator.cs GameHUD.cs; do
  if [ -f "$f" ]; then
    git mv -f "$f" "GameScripts/$f" 2>/dev/null || mv -f "$f" "GameScripts/$f"
  fi
done
if [ -n "$(git status --porcelain)" ]; then
  git add -A
  git -c user.name="Codespace" -c user.email="codespace@users.noreply.github.com" commit -m "Add GameScripts (PlayerController, MapGenerator, GameHUD) and setup script" >/dev/null 2>&1 || true
  git push >/dev/null 2>&1 || echo "NOTE: git push skipped/failed (files are still in the workspace)"
fi
ls -la GameScripts || true

echo "=== [1/6] apt update + XFCE / noVNC stack ==="
$APT update -y
$APT install -y xfce4 xfce4-goodies novnc websockify x11vnc xvfb gnupg wget ca-certificates dbus-x11

echo "=== [2/6] Unity Hub repository + install ==="
wget -qO - https://hub.unity3d.com/linux/keys/public | gpg --dearmor | sudo tee /usr/share/keyrings/Unity_Technologies_ApS.gpg > /dev/null
sudo sh -c 'echo "deb [signed-by=/usr/share/keyrings/Unity_Technologies_ApS.gpg] https://hub.unity3d.com/linux/repos/deb stable main" > /etc/apt/sources.list.d/unityhub.list'
$APT update -y
if ! $APT install -y unityhub; then
  echo "WARN: unityhub apt install failed - will try AppImage fallback"
  mkdir -p "$HOME/Applications"
  wget -q -O "$HOME/Applications/UnityHub.AppImage" "https://public-cdn.cloud.unity3d.com/hub/prod/UnityHub.AppImage" \
    && chmod +x "$HOME/Applications/UnityHub.AppImage" \
    && echo "Unity Hub AppImage downloaded to ~/Applications" \
    || echo "WARN: AppImage fallback also failed"
fi

echo "=== [3/5] stopping old display processes ==="
pkill -f "websockify.*6080" 2>/dev/null || true
pkill -f "x11vnc -display :1" 2>/dev/null || true
pkill -f "startxfce4" 2>/dev/null || true
pkill -f "Xvfb :1" 2>/dev/null || true
sleep 1

echo "=== [4/5] starting 1024x600 virtual display on :1 ==="
nohup Xvfb :1 -screen 0 1024x600x16 > /tmp/xvfb.log 2>&1 &
sleep 2
DISPLAY=:1 nohup startxfce4 > /tmp/xfce.log 2>&1 &
sleep 4
nohup x11vnc -display :1 -nopw -listen localhost -xkb -forever > /tmp/x11vnc.log 2>&1 &
sleep 2
# NOTE: -ncache/-ncache_cr are intentionally NOT used: they make the framebuffer
# much taller than 1024x600, which breaks scaling in noVNC (tiny garbled view).
nohup websockify --web=/usr/share/novnc/ 6080 localhost:5900 > /tmp/websockify.log 2>&1 &
sleep 2

echo "=== [5/5] status ==="
pgrep -a Xvfb || echo "Xvfb NOT running"
pgrep -a x11vnc || echo "x11vnc NOT running"
pgrep -a websockify || echo "websockify NOT running"
pgrep -a startxfce4 > /dev/null && echo "XFCE session: running" || echo "XFCE session: check /tmp/xfce.log"
if command -v unityhub >/dev/null 2>&1; then
  echo "Unity Hub: $(command -v unityhub)"
else
  echo "Unity Hub binary NOT found"
fi
echo "Port 6080 listening: $(ss -ltn 2>/dev/null | grep -c ':6080')"
echo "=== SETUP_DONE ==="
