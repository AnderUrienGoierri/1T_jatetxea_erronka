# Portainer (Ubuntu DMZ) eta Sarbideak

## 1. Portainer (Docker Kudeaketa)
- **URL:** `https://192.168.20.5:9443`
- **Instalazio lekua:** Ubuntu DMZ (`Erronka-Ubuntu` VM-an eta `1taldea-dmz` makina fisikoan) Docker edukiontzi gisa (`portainer/portainer-ce:latest`)
- **Bolumena:** `portainer_data`
- **Instalazio komandoa:**
  ```bash
  docker volume create portainer_data
  docker run -d -p 9443:9443 --name portainer --restart=always -v /var/run/docker.sock:/var/run/docker.sock -v portainer_data:/data portainer/portainer-ce:latest
  ```
- **Setup token-a lortzeko (lehen aldian):**
  ```bash
  docker logs portainer 2>&1 | grep -i token
  ```
- **Mahaigaineko sarbide zuzena (Windows):**
  ```powershell
  Set-Content -Path "$env:USERPROFILE\Desktop\Portainer (DMZ).url" -Value "[InternetShortcut]`nURL=https://192.168.20.5:9443"
  ```
- **Berrabiarazteko (behar izanez gero):**
  ```bash
  docker restart portainer
  ```

## 2. VirtualBox Port-Forwarding (SSH)
- **`Erronka-Ubuntu` (DMZ):** `ssh -p 2230 ander@127.0.0.1`
- **`Erronka-WinServer2025`:** `ssh -p 2231 administrador@127.0.0.1`
- **`Erronka-Windows11-Pro`:** `ssh -p 2232 ander@127.0.0.1`

## 3. Makina Fisikoak (SSH)
- **OPNsense:** `ssh root@192.168.10.1`
- **Windows Server 2025:** `ssh administrador@192.168.10.5`
- **Ubuntu DMZ:** `ssh taldea1@192.168.20.5`

## 4. OPNsense DMZ -> Internet
- **Firewall > Rules (`DMZ`):** `Pass` | `Direction: In` | `IPv4` | `Protocol: any` | `Source: DMZ network` | `Destination: any`
