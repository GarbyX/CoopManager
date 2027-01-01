#!/usr/bin/env bash
set -euo pipefail

if ! command -v dotnet >/dev/null 2>&1; then
    curl --fail --silent --show-error --location https://dot.net/v1/dotnet-install.sh \
        --output /tmp/dotnet-install.sh
    bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$HOME/.dotnet"
    export PATH="$HOME/.dotnet:$PATH"
fi

: "${API_BASE_URL:?Set the Vercel API_BASE_URL environment variable to the deployed HTTPS API URL.}"

dotnet publish CoopManager.Web/CoopManager.Web.Client/CoopManager.Web.Client.csproj \
    --configuration Release \
    --output publish

node - "$API_BASE_URL" publish/wwwroot/appsettings.json <<'NODE'
const fs = require("node:fs");
const [apiBaseUrl, settingsPath] = process.argv.slice(2);
const parsedUrl = new URL(apiBaseUrl);

if (parsedUrl.protocol !== "https:") {
    throw new Error("API_BASE_URL must use HTTPS.");
}

const settings = JSON.parse(fs.readFileSync(settingsPath, "utf8"));
settings.ApiSettings.BaseUrl = apiBaseUrl.replace(/\/+$/, "");
fs.writeFileSync(settingsPath, `${JSON.stringify(settings, null, 2)}\n`);

for (const extension of ["br", "gz"]) {
    const compressedSettingsPath = `${settingsPath}.${extension}`;
    if (fs.existsSync(compressedSettingsPath)) {
        fs.rmSync(compressedSettingsPath);
    }
}
NODE
