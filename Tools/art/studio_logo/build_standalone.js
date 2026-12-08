// Packs logo.html and its traced pieces (svg/) into one file that opens anywhere: logo_standalone.html.
const fs = require("fs");
const path = require("path");
const here = __dirname;
let html = fs.readFileSync(path.join(here, "logo.html"), "utf8");
const names = fs.readdirSync(path.join(here, "svg")).filter(f => f.endsWith(".svg")).map(f => f.slice(0, -4));
const table = names.map(n => `${JSON.stringify(n)}: "data:image/svg+xml;base64,${
  fs.readFileSync(path.join(here, "svg", n + ".svg")).toString("base64")}"`).join(",\n");
html = html.replace("const NS = ", `const EMBEDDED = {\n${table}\n};\nconst NS = `);
html = html.replace("img.setAttribute(\"href\", `svg/${name}.svg`);", "img.setAttribute(\"href\", EMBEDDED[name]);");
html = html.replace("arm.hand.setAttribute(\"href\", \"svg/capybara_hand.svg\");", "arm.hand.setAttribute(\"href\", EMBEDDED.capybara_hand);");
fs.writeFileSync(path.join(here, "logo_standalone.html"), html);
console.log(`${names.length} pieces, ${(fs.statSync(path.join(here, "logo_standalone.html")).size / 1e6).toFixed(1)} MB`);
