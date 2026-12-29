using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using WildJacks.Core.Updates;

namespace WildJacks.Game;

/// <summary>
/// Where players get a newer build (ADR 0040), and the update check Settings runs when it opens: one GET to GitHub's
/// public releases API, compared with the installed version by <see cref="UpdateCheck"/> (Core). The fixed "playtest"
/// release, whose files CI replaces on every release, stays as a fallback. Store builds must change this to the store's
/// own update path.
/// </summary>
public static class Updates
{
    private const string Repo = UpdateCheck.Repository;

    /// <summary>The version CI stamps into <c>application/config/version</c>: the release tag, or "dev-sha" for other builds.</summary>
    public static string InstalledVersion
    {
        get
        {
            var version = ProjectSettings.GetSetting("application/config/version").AsString();
            return string.IsNullOrEmpty(version) ? "dev" : version;
        }
    }

    /// <summary>The newest test build for this platform (the fixed playtest file), or null where there is none (for example macOS).</summary>
    public static string? LatestDownloadUrl => Asset is { } asset ? $"{Repo}/releases/download/playtest/{asset}" : null;

    public static string AllReleasesUrl => $"{Repo}/releases";

    private static string? Asset => OS.GetName() switch
    {
        "Android" => "LockAndSlam-android.apk",
        "Windows" => "LockAndSlam-windows.zip",
        "Linux" => "LockAndSlam-linux.zip",
        _ => null,
    };

    /// <summary>This platform's build, for picking a release's file; null where there is none.</summary>
    public static UpdatePlatform? Platform => OS.GetName() switch
    {
        "Android" => UpdatePlatform.Android,
        "Windows" => UpdatePlatform.Windows,
        "Linux" => UpdatePlatform.Linux,
        _ => null,
    };

    /// <summary>
    /// Asks for the newest release and reports the result once. Null (the default) means no update check: only a normal
    /// launch sets <see cref="GitHub"/> (<see cref="Main"/>), so the smoke test and the headless checks never touch the
    /// network; checks may set a fake one with <see cref="UseFetcher"/>.
    /// </summary>
    private static Action<Node, Action<UpdateResult>>? _fetcher;

    /// <summary>Whether Settings runs the update check in this run.</summary>
    public static bool CheckEnabled => _fetcher is not null;

    /// <summary>Sets (or with null, turns off) the update check, and forgets any result from before.</summary>
    public static void UseFetcher(Action<Node, Action<UpdateResult>>? fetcher)
    {
        _fetcher = fetcher;
        _cached = null;
        _waiting = null;
    }

    private static UpdateResult? _cached;
    private static ulong _cachedAtMsec;
    private static List<Action<UpdateResult>>? _waiting;

    /// <summary>
    /// Calls <paramref name="done"/> with the update check's result: at once with a recent one (about ten minutes, see
    /// <see cref="UpdateCheck.IsFresh"/>), else after the one request in flight, starting it if none is. Never blocks.
    /// Callers check they're still on screen before using a late result. Does nothing while the check is off.
    /// </summary>
    public static void Check(Node host, Action<UpdateResult> done)
    {
        if (_fetcher is not { } fetch)
        {
            return;
        }

        if (_cached is { } cached && UpdateCheck.IsFresh(cached, (Time.GetTicksMsec() - _cachedAtMsec) / 1000.0))
        {
            done(cached);
            return;
        }

        if (_waiting is { } waiting)
        {
            waiting.Add(done); // one request at a time, however often Settings opens
            return;
        }

        var callers = new List<Action<UpdateResult>> { done };
        _waiting = callers;
        fetch(host.GetTree().Root, result =>
        {
            if (!ReferenceEquals(_waiting, callers))
            {
                return; // the check was reset (UseFetcher) while this was in flight
            }

            _cached = result;
            _cachedAtMsec = Time.GetTicksMsec();
            _waiting = null;
            foreach (var caller in callers)
            {
                caller(result);
            }
        });
    }

    /// <summary>Request timeout, in seconds.</summary>
    private const double TimeoutSeconds = 8;

    /// <summary>
    /// The real fetcher: one GET to the releases API with Godot's <see cref="HttpRequest"/>. TLS with the default
    /// certificate checks; the game sets only Accept and a User-Agent naming the game and its version (Godot adds Host and Accept-Encoding); no token, no body,
    /// nothing else sent. The answer is capped at <see cref="UpdateCheck.MaxBodyBytes"/> and read by Core as untrusted.
    /// The request node sits on the root, so it outlives Settings; Settings ignores a result that comes after it closed.
    /// </summary>
    public static void GitHub(Node root, Action<UpdateResult> done)
    {
        var request = new HttpRequest { Timeout = TimeoutSeconds, BodySizeLimit = UpdateCheck.MaxBodyBytes, MaxRedirects = 3 };
        var finished = false;
        void Finish(UpdateResult result)
        {
            if (finished)
            {
                return;
            }

            finished = true;
            request.QueueFree();
            done(result);
        }

        request.RequestCompleted += (result, code, _, body) => Finish(
            result != (long)HttpRequest.Result.Success ? new UpdateResult.Failed($"request failed ({(HttpRequest.Result)result})")
            : code != 200 ? new UpdateResult.Failed($"HTTP {code}")
            : UpdateCheck.Evaluate(InstalledVersion, body, Platform));
        string[] headers = { "Accept: application/vnd.github+json", $"User-Agent: LockAndSlam/{UserAgentVersion}" };
        // Deferred: the root may be busy setting up its children when Settings opens.
        Callable.From(() =>
        {
            root.AddChild(request);
            var error = request.Request(UpdateCheck.ReleasesApiUrl, headers, HttpClient.Method.Get);
            if (error != Error.Ok)
            {
                Finish(new UpdateResult.Failed($"request not sent ({error})"));
            }
        }).CallDeferred();
    }

    /// <summary>The installed version as it goes in the User-Agent header: only characters a version uses.</summary>
    private static string UserAgentVersion =>
        new string(InstalledVersion.Where(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_').Take(40).ToArray()) is { Length: > 0 } v ? v : "dev";
}
