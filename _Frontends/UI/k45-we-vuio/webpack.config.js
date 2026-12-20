const path = require("path");
const MOD = require("./mod.json");
const MiniCssExtractPlugin = require("mini-css-extract-plugin");
const { CSSPresencePlugin } = require("./tools/css-presence");
const TerserPlugin = require("terser-webpack-plugin");
const gray = (text) => `\x1b[90m${text}\x1b[0m`;

const CSII_USERDATAPATH = process.env.CSII_USERDATAPATH;

const SRC_DIR = path.join(__dirname, "src");
const VUIO_COMMONS_SRC = path.resolve(__dirname, "..", "_shared", "vuio-commons", "src");
const VUIO_COMMONS_PACKAGE = path.resolve(__dirname, "node_modules", "@klyte45", "vuio-commons");

/** @param {string} resourcePath */
function isModBundledSource(resourcePath) {
  const normalized = resourcePath.replace(/\\/g, "/").toLowerCase();
  if (normalized.includes("/node_modules/")) {
    return normalized.includes("/@klyte45/vuio-commons/");
  }
  return (
    normalized.includes("/k45-we-vuio/") ||
    normalized.includes("/_shared/vuio-commons/")
  );
}

const banner = `
 * Cities: Skylines II UI Module
 *
 * Id: ${MOD.id}
 * Author: ${MOD.author}
 * Version: ${MOD.version}
 * Dependencies: ${MOD.dependencies.join(",")}
`;

module.exports = (en) => {
  if (!CSII_USERDATAPATH && !en.production) {
    throw "CSII_USERDATAPATH environment variable is not set, ensure the CSII Modding Toolchain is installed correctly";
  }
  const outputDir = CSII_USERDATAPATH
    ? `${CSII_USERDATAPATH}\\Mods\\BelzontWE\\UI`
    : path.join(__dirname, "dist");
  const outDir = en.production ? "dist" : outputDir;
  return {
    mode: "production",
    stats: "none",
    entry: {
      [MOD.id]: "./src/index.tsx",
    },
    externalsType: "window",
    externals: {
      react: "React",
      "react-dom": "ReactDOM",
      "cs2/modding": "cs2/modding",
      "cs2/api": "cs2/api",
      "cs2/bindings": "cs2/bindings",
      "cs2/l10n": "cs2/l10n",
      "cs2/ui": "cs2/ui",
      "cs2/input": "cs2/input",
      "cs2/utils": "cs2/utils",
      "cohtml/cohtml": "cohtml/cohtml",
    },
    module: {
      rules: [
        {
          test: /\.tsx?$/,
          use: "ts-loader",
          exclude: (resourcePath) => !isModBundledSource(resourcePath),
        },
        {
          test: /\.s?css$/,
          exclude: (resourcePath) => !isModBundledSource(resourcePath),
          use: [
            MiniCssExtractPlugin.loader,
            {
              loader: "css-loader",
              options: {
                url: true,
                importLoaders: 1,
                modules: {
                  auto: true,
                  exportLocalsConvention: "camelCase",
                  localIdentName: "[local]_[hash:base64:3]",
                },
              },
            },
            {
              loader: "sass-loader",
              options: {
                sassOptions: {
                  loadPaths: [
                    path.resolve(__dirname, "node_modules"),
                    VUIO_COMMONS_SRC,
                    path.join(VUIO_COMMONS_SRC, "styles"),
                  ],
                },
              },
            },
          ],
        },
        {
          test: /\.(png|jpe?g|gif|svg)$/i,
          type: "asset/resource",
          generator: {
            filename: "images/[name][ext][query]",
          },
        },
      ],
    },
    resolve: {
      extensions: [".tsx", ".ts", ".js"],
      modules: ["node_modules", path.join(__dirname, "src")],
      alias: {
        "mod.json": path.resolve(__dirname, "mod.json"),
        "#components": path.join(SRC_DIR, "components"),
        "#enum": path.join(SRC_DIR, "enum"),
        "#service": path.join(SRC_DIR, "service"),
        "#utility": path.join(SRC_DIR, "utility"),
        "#styles": path.join(SRC_DIR, "style"),
        "#images": path.join(SRC_DIR, "images"),
      },
    },
    output: {
      path: path.resolve(__dirname, outDir),
      library: {
        type: "module",
      },
      publicPath: `coui://ui-mods/`,
    },
    optimization: {
      minimize: true,
      minimizer: [
        new TerserPlugin({
          extractComments: {
            banner: () => banner,
          },
        }),
      ],
    },
    experiments: {
      outputModule: true,
    },
    plugins: [
      new MiniCssExtractPlugin(),
      new CSSPresencePlugin(),
      {
        apply(compiler) {
          let runCount = 0;
          compiler.hooks.done.tap("AfterDonePlugin", (stats) => {
            console.log(stats.toString({ colors: true }));
            console.log(`\n🔨 ${!runCount++ ? "Built" : "Updated"} ${MOD.id}`);
            console.log("   " + gray(outDir) + "\n");
          });
        },
      },
    ],
  };
}