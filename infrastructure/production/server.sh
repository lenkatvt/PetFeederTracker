#!/bin/bash
# Prepares a new Ubuntu server once: Docker, and security updates that install themselves. Run it with sudo.
set -euo pipefail
[ "$(id -u)" = 0 ] || { echo "Gebruik: sudo ./server.sh"; exit 1; }
. /etc/os-release
[ "$ID" = ubuntu ] || { echo "Dit script is voor Ubuntu."; exit 1; }

export DEBIAN_FRONTEND=noninteractive
# A new server is often still installing updates by itself.
wait="-o DPkg::Lock::Timeout=600"
apt-get $wait update
apt-get $wait -y upgrade
apt-get $wait -y install docker.io docker-compose-v2 docker-buildx unattended-upgrades

cat > /etc/apt/apt.conf.d/52petfeeder <<'SETTINGS'
APT::Periodic::Update-Package-Lists "1";
APT::Periodic::Unattended-Upgrade "1";
Unattended-Upgrade::Automatic-Reboot "true";
Unattended-Upgrade::Automatic-Reboot-Time "03:30";
SETTINGS

# Logging in only works with a key, never with a password.
cat > /etc/ssh/sshd_config.d/01-petfeeder.conf <<'SETTINGS'
PasswordAuthentication no
KbdInteractiveAuthentication no
PermitRootLogin no
SETTINGS
sshd -t
systemctl reload ssh

# Building the app takes more memory than running it.
if [ ! -e /swapfile ]; then
  fallocate -l 2G /swapfile
  chmod 600 /swapfile
  mkswap /swapfile
  swapon /swapfile
  echo "/swapfile none swap sw 0 0" >> /etc/fstab
fi

systemctl enable --now docker
[ -z "${SUDO_USER:-}" ] || usermod -aG docker "$SUDO_USER"
echo "Klaar. Log uit en weer in voordat je verdergaat."
