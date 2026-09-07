using Belzont.Interfaces;
using Belzont.Utils;
using BelzontWE.Commons.Utils.AssetPipeline;
using BelzontWE.Sprites;
using cohtml.Net;
using Colossal.UI;
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Web;
using UnityEngine;
using IOPath = System.IO.Path;

namespace BelzontWE
{
    public class GameUIResourceHandlerOverrides : Redirector, IRedirectableWorldless
    {
        private static readonly ConstructorInfo s_resourceRequestCtor = typeof(cohtml.Net.ResourceRequest).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(IntPtr), typeof(bool)], null);
        private static readonly ConstructorInfo s_resourceResponseCtor = typeof(cohtml.Net.ResourceResponse).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(IntPtr), typeof(bool)], null);
        private static readonly ConstructorInfo s_resourceStreamResponseCtor = typeof(cohtml.Net.ResourceStreamResponse).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(IntPtr), typeof(bool)], null);

        public void Awake()
        {
            AddRedirect(typeof(ResourceHandler).GetMethod("SwigDirectorOnResourceRequest", RedirectorUtils.allFlags), GetType().GetMethod(nameof(BeforeSwigDirectorOnResourceRequest), RedirectorUtils.allFlags));
            AddRedirect(typeof(ResourceHandler).GetMethod("SwigDirectorOnResourceStreamRequest", RedirectorUtils.allFlags), GetType().GetMethod(nameof(BeforeSwigDirectorOnResourceStreamRequest), RedirectorUtils.allFlags));
        }

        private static bool BeforeSwigDirectorOnResourceRequest(IntPtr request, IntPtr response, IntPtr swigId)
        {
            return BeforeOnResourceRequest(CreateRequest(request), CreateResponse(response));
        }

        private static bool BeforeSwigDirectorOnResourceStreamRequest(IntPtr request, IntPtr response, IntPtr swigId)
        {
            return BeforeOnResourceStreamRequest(CreateRequest(request), CreateStreamResponse(response));
        }

        private static IResourceRequest CreateRequest(IntPtr request) => request == IntPtr.Zero
            ? null
            : (IResourceRequest)s_resourceRequestCtor.Invoke([request, false]);

        private static IResourceResponse CreateResponse(IntPtr response) => response == IntPtr.Zero
            ? null
            : (IResourceResponse)s_resourceResponseCtor.Invoke([response, false]);

        private static IResourceStreamResponse CreateStreamResponse(IntPtr response) => response == IntPtr.Zero
            ? null
            : (IResourceStreamResponse)s_resourceStreamResponseCtor.Invoke([response, false]);

        private static bool BeforeOnResourceRequest(IResourceRequest request, IResourceResponse response)
        {
            if (request == null || response == null)
            {
                return true;
            }
            return BeforeOnResourceRequest(ref request, ref response);
        }

        private static bool BeforeOnResourceRequest(ref IResourceRequest request, ref IResourceResponse response)
        {
            var url = request.GetURL();
            if (BasicIMod.TraceMode) LogUtils.DoTraceLog("RES URL = " + url);
            if (url.StartsWith("coui://we.k45/_fonts/"))
            {
                var fontName = url["coui://we.k45/_fonts/".Length..];
                if (FontServer.Instance.TryGetFont(fontName, out var fontData))
                {
                    var arrData = fontData.Font._font.data.ArrayData;
                    var size = (ulong)arrData.Length;
                    var space = response.GetSpace(size);
                    Marshal.Copy(arrData, 0, space, arrData.Length);
                    response.Finish(ResourceResponse.Status.Success);
                    return false;
                }
            }
            else if (url.StartsWith("coui://we.k45/_css/"))
            {
                var fontName = url["coui://we.k45/_css/".Length..];
                if (FontServer.Instance.TryGetFont(fontName, out var font))
                {
                    response.SetStatus(200);
                    var data = Encoding.UTF8.GetBytes($"  @font-face {{\r\n        font-family: \"K45WE_{font.Guid}\";\r\n        src: url(coui://we.k45/_fonts/{fontName}) format('truetype');\r\n    }}");
                    var size = (ulong)data.Length;
                    var space = response.GetSpace(size);
                    Marshal.Copy(data, 0, space, data.Length);
                    response.Finish(ResourceResponse.Status.Success);
                    return false;
                }
                else
                {
                    LogUtils.DoWarnLog($"Font not found in FontServer: '{fontName}'");
                }
            }
            else if (url.StartsWith("coui://we.k45/_textureAtlas/"))
            {
                var atlasName = HttpUtility.UrlDecode(url["coui://we.k45/_textureAtlas/".Length..]);

                if (WEAtlasesLibrary.Instance.TryGetAtlas(atlasName, out var textureAtlas))
                {
                    if (TryGetAtlasPreviewPng(atlasName, textureAtlas, out var data))
                    {
                        response.SetStatus(200);
                        var size = (ulong)data.Length;
                        var space = response.GetSpace(size);
                        Marshal.Copy(data, 0, space, data.Length);
                        response.Finish(ResourceResponse.Status.Success);
                        return false;
                    }
                }
            }
            return true;
        }

        private static bool BeforeOnResourceStreamRequest(IResourceRequest request, IResourceStreamResponse response)
        {
            if (request == null || response == null)
            {
                return true;
            }
            return BeforeOnResourceStreamRequest(ref request, ref response);
        }

        private static bool BeforeOnResourceStreamRequest(ref IResourceRequest request, ref IResourceStreamResponse response)
        {
            var url = request.GetURL();
            if (BasicIMod.TraceMode) LogUtils.DoTraceLog("STR URL = " + url);
            if (url.StartsWith("coui://we.k45/_fonts/"))
            {
                var fontName = url["coui://we.k45/_fonts/".Length..];
                if (FontServer.Instance.TryGetFont(fontName, out var fontData))
                {
                    var arrData = fontData.Font._font.data.ArrayData;
                    response.SetStreamReader(new StreamReader(arrData));
                    response.Finish(ResourceStreamResponse.Status.Success);
                    return false;
                }
            }
            else if (url.StartsWith("coui://we.k45/_css/"))
            {
                var fontName = url["coui://we.k45/_css/".Length..];
                if (FontServer.Instance.TryGetFont(fontName, out var entity))
                {
                    var data = Encoding.UTF8.GetBytes($"  @font-face {{\r\n        font-family: \"K45WE_{entity.Guid}\";\r\n        src: url(coui://we.k45/_fonts/{fontName}) format('truetype');\r\n    }}");
                    response.SetStreamReader(new StreamReader(data));
                    response.Finish(ResourceStreamResponse.Status.Success);
                    return false;
                }
                else
                {
                    LogUtils.DoWarnLog($"Font not found in FontServer: '{fontName}'");
                }
            }
            else if (url.StartsWith("coui://we.k45/_textureAtlas/"))
            {
                var atlasName = HttpUtility.UrlDecode(url["coui://we.k45/_textureAtlas/".Length..]);

                if (WEAtlasesLibrary.Instance.TryGetAtlas(atlasName, out var textureAtlas)
                    && TryGetAtlasPreviewPng(atlasName, textureAtlas, out var pngData))
                {
                    response.SetStreamReader(new StreamReader(pngData));
                    response.Finish(ResourceStreamResponse.Status.Success);
                    return false;
                }
            }
            return true;
        }

        private static bool TryGetAtlasPreviewPng(string atlasName, Font.WETextureAtlas textureAtlas, out byte[] pngData)
        {
            pngData = null;
            Texture2D sourceTexture = null;
            Texture2D readableTexture = null;
            bool destroyReadable = false;
            bool destroySource = false;

            try
            {
                sourceTexture = textureAtlas.Main_preview;

                if (sourceTexture == null)
                {
                    var cachePath = atlasName.Contains(":")
                        ? IOPath.Combine(WEAtlasesLibrary.CACHED_VT_FOLDER, atlasName.Replace(':', IOPath.DirectorySeparatorChar) + ".cache.we.bc7")
                        : IOPath.Combine(WEAtlasesLibrary.CACHED_VT_FOLDER, $"{atlasName}.cache.we.bc7");

                    var cachedFile = KAtlasCacheFile.ReadFrom(cachePath);
                    if (cachedFile?.LayerBC7 == null || cachedFile.LayerBC7.Length == 0 || cachedFile.LayerBC7[0] == null)
                    {
                        return false;
                    }

                    sourceTexture = WEAtlasBC7Utils.CreateFromBC7(cachedFile.Width, cachedFile.Height, cachedFile.LayerBC7[0], false);
                    destroySource = true;
                }

                readableTexture = sourceTexture.MakeReadable(out var isCopy);
                destroyReadable = isCopy;
                pngData = readableTexture.EncodeToPNG();
                return pngData != null && pngData.Length > 0;
            }
            catch (System.Exception ex)
            {
                LogUtils.DoWarnLog($"[GameUIResourceHandlerOverrides] Failed to fetch atlas preview for '{atlasName}': {ex.GetType().Name}: {ex.Message}");
                return false;
            }
            finally
            {
                if (destroyReadable && readableTexture)
                {
                    GameObject.Destroy(readableTexture);
                }
                if (destroySource && sourceTexture)
                {
                    GameObject.Destroy(sourceTexture);
                }
            }
        }
    }
}
