"""Renders the hit moments' sounds (render.html) with Edge into studio/frontend/src/assets/moments/<id>.wav.
render.py <id> ... saves only those: rendering again changes every file by a rounding step."""
import base64, http.server, pathlib, subprocess, sys, tempfile, threading

here = pathlib.Path(__file__).resolve().parent
target = here.parents[1] / "studio/frontend/src/assets/moments"
edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
result, done = [], threading.Event()


class Page(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        self.send_response(200 if self.path in ("/", "/moments.json") else 404)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.end_headers()
        if self.path == "/":
            self.wfile.write((here / "render.html").read_bytes())
        elif self.path == "/moments.json":
            self.wfile.write((target / "moments.json").read_bytes())

    def do_POST(self):
        result.append(self.rfile.read(int(self.headers["Content-Length"])).decode())
        self.send_response(204)
        self.end_headers()
        done.set()

    def log_message(self, *args):
        pass


server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Page)
threading.Thread(target=server.serve_forever, daemon=True).start()
with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as profile:
    browser = subprocess.Popen([edge, "--headless=new", "--disable-gpu", "--no-first-run", f"--user-data-dir={profile}", f"http://127.0.0.1:{server.server_port}/"],
                               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    done.wait(40)
    browser.terminate()
    browser.wait(10)
if not result or result[0].startswith("failed"):
    raise SystemExit("not rendered: " + (result[0] if result else "no answer from the page"))
target.mkdir(parents=True, exist_ok=True)
for line in result[0].splitlines():
    name, peak, data = line.split()
    if sys.argv[1:] and name not in sys.argv[1:]:
        continue
    raw = base64.b64decode(data)
    (target / f"{name}.wav").write_bytes(raw)
    print(f"{name}.wav: {len(raw) // 1024} KB, {(len(raw) - 44) / 88200:.2f} s, peak before levelling {peak}")
