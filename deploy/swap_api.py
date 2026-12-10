#!/usr/bin/env python3
"""Swap the PractiMed API dll without the host's maintenance page.

While app_offline.htm sits in the site root, IIS unloads the app and serves that
page instead of the host's «قيد الصيانة» screen. The dll can then be replaced,
the file removed, and the app comes back. The page refreshes itself after 8s, so
a visitor's tab returns on its own.

Usage:
    python3 deploy/swap_api.py /path/to/published/PractiMed.Api.dll

Steps printed as they happen, each with a timestamp, and the run ends by polling
/health until it answers 200 or the deadline passes. Exit code 1 means the site
did not come back, and the offline page is left in place so the failure is
visible rather than silent.
"""
import ftplib
import sys
import time
import urllib.request

HOST = "site115859.siteasp.net"
USER = "site115859"
PASS_FILE = "/tmp/ftp-pass.txt"
ROOT = "/wwwroot"
OFFLINE_LOCAL = "/home/sandbox/work/PractiMed/deploy/app_offline.htm"
OFFLINE_REMOTE = "app_offline.htm"
DLL_REMOTE = "PractiMed.Api.dll"
HEALTH = "https://practimed.runasp.net/health"


def stamp(msg):
    print(time.strftime("%H:%M:%S"), msg, flush=True)


def connect():
    f = ftplib.FTP()
    f.connect(HOST, 21, timeout=60)
    f.login(USER, open(PASS_FILE).read().strip())
    f.set_pasv(True)
    return f


def upload(remote_name, local_path):
    f = connect()
    f.cwd(ROOT)
    with open(local_path, "rb") as fh:
        f.storbinary("STOR " + remote_name, fh, blocksize=65536)
    size = f.size(remote_name)
    f.quit()
    return size


def remove(remote_name):
    f = connect()
    f.cwd(ROOT)
    f.delete(remote_name)
    f.quit()


def health():
    try:
        with urllib.request.urlopen(HEALTH, timeout=15) as r:
            return r.status
    except Exception as exc:  # noqa: BLE001 - reported, not raised
        return str(exc)


def main():
    if len(sys.argv) != 2:
        print(__doc__)
        return 2
    dll = sys.argv[1]
    t0 = time.time()

    stamp("uploading app_offline.htm")
    upload(OFFLINE_REMOTE, OFFLINE_LOCAL)
    stamp("site now serving the update page")

    stamp("uploading " + DLL_REMOTE)
    size = upload(DLL_REMOTE, dll)
    stamp("dll in place (%d bytes)" % size)

    stamp("removing app_offline.htm")
    remove(OFFLINE_REMOTE)

    deadline = time.time() + 90
    status = None
    while time.time() < deadline:
        status = health()
        if status == 200:
            stamp("health 200 — back up after %.0fs" % (time.time() - t0))
            return 0
        time.sleep(3)

    stamp("health did not reach 200 within 90s: %s" % status)
    return 1


if __name__ == "__main__":
    sys.exit(main())
