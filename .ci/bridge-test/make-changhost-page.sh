#!/bin/bash
set -e
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
build="$root/HostProject/Build/WebGL"
python3 - "$build/index.html" "$build/index-changhost.html" <<'PY'
import sys

source, target = sys.argv[1], sys.argv[2]
shim = """<script>
  (function () {
    function b64url(object) {
      return btoa(JSON.stringify(object)).replace(/=+$/, "").replace(/\\+/g, "-").replace(/\\//g, "_");
    }
    function fakeJwt(subject) {
      var exp = Math.floor(Date.now() / 1000) + 3600;
      return b64url({ alg: "none", typ: "JWT" }) + "." + b64url({ sub: subject, exp: exp }) + ".fake";
    }
    var host = { onmessage: null, received: [] };
    function reply(type, id, payload) {
      var envelope = { v: 1, type: type, payload: payload || {} };
      if (id) { envelope.id = id; }
      setTimeout(function () {
        if (host.onmessage) { host.onmessage({ data: JSON.stringify(envelope) }); }
      }, 0);
    }
    host.postMessage = function (text) {
      var message = JSON.parse(text);
      host.received.push({ type: message.type, kind: typeof text });
      if (message.type === "ready") {
        reply("launch", null, {
          token: fakeJwt("fake-player"), env: "dev",
          apiUrl: "https://dev-api.kruchaang.win", contentUrl: "https://content.kruchaang.win/dev/",
          uiLang: "English", learnLang: "Thai", platform: "android"
        });
      } else if (message.type === "auth.refresh") {
        reply("auth.token", message.id, { token: fakeJwt("fake-player-refreshed") });
      }
    };
    window.changHost = host;
  })();
</script>
"""
text = open(source, encoding="utf-8").read()
marker = "<head>"
index = text.index(marker) + len(marker)
open(target, "w", encoding="utf-8").write(text[:index] + "\n" + shim + text[index:])
PY
echo "$build/index-changhost.html"
