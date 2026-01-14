using System;
using System.Net;
using System.Text;
using System.Threading;
using System.Collections.Concurrent;
using UnityEngine;

// Lightweight HTTP bridge for n8n: exposes /perception and /action endpoints.
// Runs HttpListener in a background thread; dispatches to Unity main thread via queues.
public class N8NHttpBridge : MonoBehaviour
{
    [Header("HTTP Settings")]
    public int port = 8787;
    [Tooltip("Host binding: use 0.0.0.0 for all interfaces, localhost for local only, or specific IP.")]
    public string host = "localhost";
    public bool verboseLogs = true;

    private HttpListener _listener;
    private Thread _listenerThread;
    private readonly ConcurrentQueue<Action> _mainThreadActions = new ConcurrentQueue<Action>();
    private volatile bool _running = false;
    private WorldController _world;

    void Awake()
    {
        _world = FindFirstObjectByType<WorldController>();
        if (_world == null)
        {
            Debug.LogError("N8NHttpBridge: WorldController not found in scene.");
        }
        _listener = new HttpListener();
        // Bind to configured host. For external access, set host to 0.0.0.0 or a specific IP.
        _listener.Prefixes.Add($"http://{host}:{port}/");
    }

    void OnEnable()
    {
        try
        {
            _listener.Start();
            _running = true;
            _listenerThread = new Thread(HandleRequests) { IsBackground = true };
            _listenerThread.Start();
            if (verboseLogs) Debug.Log($"N8NHttpBridge listening on http://{host}:{port}/");
        }
        catch (Exception ex)
        {
            Debug.LogError($"N8NHttpBridge failed to start: {ex.Message}");
        }
    }

    void OnDisable()
    {
        _running = false;
        try { _listener?.Stop(); } catch { }
        try { _listenerThread?.Join(500); } catch { }
    }

    void Update()
    {
        while (_mainThreadActions.TryDequeue(out var action))
        {
            action();
        }
    }

    private void HandleRequests()
    {
        while (_running && _listener.IsListening)
        {
            try
            {
                var context = _listener.GetContext();
                ThreadPool.QueueUserWorkItem(_ => ProcessRequest(context));
            }
            catch (HttpListenerException) { }
            catch (Exception ex)
            {
                Debug.LogError($"N8NHttpBridge error: {ex.Message}");
            }
        }
    }

    private void ProcessRequest(HttpListenerContext ctx)
    {
        string path = ctx.Request.Url.AbsolutePath.ToLower();
        if (path.StartsWith("/perception"))
        {
            var npcId = ctx.Request.QueryString["npc_id"] ?? "npc_1";
            EnqueueMain(() => Respond(ctx, GetWorldSafe()?.GetPerception(npcId) ?? "{\"error\":\"world_not_ready\"}"));
        }
        else if (path.StartsWith("/action"))
        {
            string body;
            using (var reader = new System.IO.StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding))
            {
                body = reader.ReadToEnd();
            }
            // Minimal JSON parse: expecting keys npc_id, action, target_id in a flat JSON. For safety, fallback defaults.
            var npcId = Extract(body, "npc_id") ?? "npc_1";
            var action = Extract(body, "action") ?? "wait";
            var target = Extract(body, "target_id") ?? string.Empty;
            EnqueueMain(() => Respond(ctx, GetWorldSafe()?.ProcessAction(npcId, action, target) ?? "{\"error\":\"world_not_ready\"}"));
        }
        else
        {
            EnqueueMain(() => Respond(ctx, "{\"status\":\"ok\"}", HttpStatusCode.OK));
        }
    }

    private void EnqueueMain(Action action)
    {
        _mainThreadActions.Enqueue(action);
    }

    private void Respond(HttpListenerContext ctx, string payload, HttpStatusCode code = HttpStatusCode.OK)
    {
        try
        {
            var buffer = Encoding.UTF8.GetBytes(payload);
            ctx.Response.StatusCode = (int)code;
            ctx.Response.ContentType = "application/json";
            ctx.Response.ContentLength64 = buffer.Length;
            ctx.Response.OutputStream.Write(buffer, 0, buffer.Length);
        }
        catch (Exception ex)
        {
            Debug.LogError($"N8NHttpBridge respond error: {ex.Message}");
        }
        finally
        {
            try { ctx.Response.OutputStream.Close(); } catch { }
        }
    }

    // Very lightweight extractor; assumes simple JSON with double quotes and no nesting conflicts for our keys.
    private string Extract(string json, string key)
    {
        if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key)) return null;
        var keyPos = json.IndexOf("\"" + key + "\"", StringComparison.OrdinalIgnoreCase);
        if (keyPos < 0) return null;
        var colonPos = json.IndexOf(':', keyPos);
        if (colonPos < 0) return null;
        var firstQuote = json.IndexOf('"', colonPos);
        if (firstQuote < 0) return null;
        var endQuote = json.IndexOf('"', firstQuote + 1);
        if (endQuote < 0) return null;
        return json.Substring(firstQuote + 1, endQuote - firstQuote - 1);
    }

    private WorldController GetWorldSafe()
    {
        if (_world == null) _world = FindObjectOfType<WorldController>();
        return _world;
    }
}
