// Starts the whole project locally (RUN-001): Postgres + Mailpit, migrations, the API and the Vite dev server.
// No dependencies. Ctrl+C stops the API and the dev server; `npm stop` stops the containers.
import { spawn, spawnSync } from "node:child_process";
import { randomBytes } from "node:crypto";
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(dirname(fileURLToPath(import.meta.url)), "..");
const isWindows = process.platform === "win32";

function run(label, command, args, cwd = root) {
  console.log(`\n▶ ${label}`);
  const result = spawnSync(command, args, { cwd, stdio: "inherit", shell: isWindows });
  if (result.status !== 0) {
    console.error(`\n✖ ${label} failed (exit ${result.status ?? "none"}). See RUN-001 troubleshooting.`);
    process.exit(result.status ?? 1);
  }
}

function start(name, command, args, cwd) {
  const child = spawn(command, args, { cwd, shell: isWindows, stdio: ["ignore", "pipe", "pipe"] });
  const prefix = (stream, out) =>
    stream.on("data", (chunk) => {
      for (const line of chunk.toString().split(/\r?\n/)) {
        if (line.length > 0) out.write(`[${name}] ${line}\n`);
      }
    });
  prefix(child.stdout, process.stdout);
  prefix(child.stderr, process.stderr);
  return child;
}

function kill(child) {
  if (child.exitCode !== null || child.pid === undefined) return;
  if (isWindows) spawnSync("taskkill", ["/pid", String(child.pid), "/T", "/F"], { stdio: "ignore" });
  else child.kill("SIGTERM");
}

// First run: make .env (docker compose) and the user-secrets (API) agree on one local-only database password.
// Values are never printed. Existing secrets and an existing .env are left alone.
const apiProject = "backend/src/Headroom.Api";
function readSecrets() {
  const out = spawnSync("dotnet", ["user-secrets", "list", "--project", apiProject], { cwd: root, shell: isWindows, encoding: "utf8" });
  const map = new Map();
  for (const line of (out.stdout ?? "").split(/\r?\n/)) {
    const at = line.indexOf(" = ");
    if (at > 0) map.set(line.slice(0, at), line.slice(at + 3));
  }
  return map;
}
function setSecret(key, value) {
  const r = spawnSync("dotnet", ["user-secrets", "set", key, value, "--project", apiProject], { cwd: root, shell: false, stdio: "ignore" });
  if (r.status !== 0) {
    console.error(`✖ Could not set the ${key} user-secret.`);
    process.exit(1);
  }
}
function ensureLocalConfig() {
  const secrets = readSecrets();
  const envPath = join(root, ".env");
  let password = /Password=([^;]+)/.exec(secrets.get("ConnectionStrings:Headroom") ?? "")?.[1];
  if (!existsSync(envPath)) {
    password ??= randomBytes(18).toString("base64url");
    writeFileSync(envPath, `POSTGRES_PASSWORD=${password}\n`);
    console.log("Created .env (local database password; git-ignored).");
  }
  if (!secrets.has("ConnectionStrings:Headroom")) {
    const fromEnv = /^POSTGRES_PASSWORD=(.+)$/m.exec(readEnv(envPath))?.[1]?.trim() ?? password;
    setSecret("ConnectionStrings:Headroom", `Host=localhost;Port=5432;Database=headroom;Username=headroom;Password=${fromEnv}`);
    console.log("Set the ConnectionStrings:Headroom user-secret.");
  }
  if (!secrets.has("Crypto:LocalDevKek")) {
    setSecret("Crypto:LocalDevKek", randomBytes(32).toString("base64"));
    console.log("Set the Crypto:LocalDevKek user-secret.");
  }
}
function readEnv(path) {
  return readFileSync(path, "utf8");
}

ensureLocalConfig();
run("Postgres and Mailpit (docker compose)", "docker", ["compose", "up", "-d", "--wait"]);
run("Restore dotnet tools", "dotnet", ["tool", "restore"]);
run("Restore NuGet packages", "dotnet", ["restore", "backend/Headroom.sln"]);
run("Apply database migrations", "dotnet", [
  "ef", "database", "update",
  "--project", "backend/src/Headroom.Infrastructure",
  "--startup-project", "backend/src/Headroom.Infrastructure",
  "--connection", `"${readSecrets().get("ConnectionStrings:Headroom")}"`,
]);
if (!existsSync(join(root, "frontend", "node_modules"))) {
  run("Install frontend packages", "npm", ["ci"], join(root, "frontend"));
}

const api = start("api", "dotnet", ["run", "--project", "backend/src/Headroom.Api"], root);
const web = start("web", "npm", ["run", "dev"], join(root, "frontend"));

console.log("\nApp      http://localhost:5173\nAPI      http://localhost:5080  (Scalar: /scalar)\nMailpit  http://localhost:8025\nCtrl+C to stop the API and the dev server; `npm stop` stops the containers.\n");

let stopping = false;
function shutdown(code) {
  if (stopping) return;
  stopping = true;
  kill(api);
  kill(web);
  process.exit(code);
}
process.on("SIGINT", () => shutdown(0));
process.on("SIGTERM", () => shutdown(0));
for (const [name, child] of [["api", api], ["web", web]]) {
  child.on("exit", (code) => {
    if (!stopping) {
      console.error(`\n✖ ${name} exited (code ${code}). Stopping.`);
      shutdown(code ?? 1);
    }
  });
}
