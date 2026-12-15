# Portainer (Ubuntu DMZ) eta Sarbideak

## 1. Portainer (Docker Kudeaketa)
- **URL:** `https://192.168.20.5:9443`
- **Instalazio lekua:** `Erronka-Ubuntu` (DMZ) Docker edukiontzi gisa (`portainer/portainer-ce:latest`)
- **Bolumena:** `portainer_data`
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

## 3. OPNsense DMZ -> Internet
- **Firewall > Rules (`DMZ`):** `Pass` | `Direction: In` | `IPv4` | `Protocol: any` | `Source: DMZ network` | `Destination: any`
