using System;
using DefenseManager.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using ExiledToolkit.Web;
using UnityEngine;

namespace DefenseManager.Adapters;

/// <summary>
/// The panel's game side, run once a frame: its open state, the view it sends to page.js, the bar on the game's Layout
/// screen, the presses the page asks for, and the power pass. Page messages arrive on the web view's thread, so
/// Exiled's Toolkit queues them and they are handled here, in this frame.
/// </summary>
internal sealed class DefenseSession
{
    private const float RefreshSeconds = 1f;
    private const float LiveCheckOffset = 0.25f;
    private const string WindowName = "DefenseManager.panel";
    private static string FailedStatus => Texts.Failed.Pick(GameLanguage.IsChinese());

    private readonly GameDefenses _game;
    private readonly PowerSession _power;
    private readonly TargetSession _targets;
    private readonly DefensePage _page;
    private readonly PageMailbox _messages = PageInbox.Listen(PageCommand.Prefix);
    private readonly PanelConfig _config;
    private KeyCode _panelKey;
    private bool _isLayoutBarEnabled;
    private readonly Action<string> _log;

    // Made once: a method handed over as a delegate is a new delegate each time, and these are handed over every frame.
    private readonly Func<bool> _isInLayout;
    private readonly Func<DefenseRead> _read;
    private readonly Func<bool> _isPanelKeyDown;
    private static readonly Func<bool> IsTyping = () => ExiledToolkit.Typing.IsActive;

    // The rows page.js already holds, so a refresh sends only the rows that changed.
    private readonly ViewDelta _delta = new();

    private readonly WebKeyboard _keyboard = new();
    private string _shownView = "";
    private float _nextRefreshAt;
    private float _nextLiveCheckAt = LiveCheckOffset;
    private bool? _sentLive;
    private bool? _loggedLive;
    private bool _isOpen;
    private bool _hasSentLayout;
    private string? _sentLayout;
    private bool _wasInLayout;
    private bool _hasReportedLayoutFailure;
    private bool _hasReportedPowerFailure;

    public DefenseSession(GameDefenses game, PowerSession power, TargetSession targets, DefensePage page, PanelConfig config, Action<string> log)
    {
        _game = game;
        _power = power;
        _targets = targets;
        _page = page;
        _config = config;
        _log = log;
        _isInLayout = game.IsInLayout;
        _read = game.Read;
        _isPanelKeyDown = () => Input.GetKeyDown(_panelKey);
    }

    /// <summary>
    /// Called on the main thread at start and after each change. The page is told the key again at the next check, and
    /// the Layout bar shows or goes with it.
    /// </summary>
    public void UseControls(KeyCode panelKey, bool isLayoutBarEnabled)
    {
        _panelKey = panelKey;
        _isLayoutBarEnabled = isLayoutBarEnabled;
        _sentLive = null;
    }

    public void Update()
    {
        var now = DefenseTicker.Now();
        _page.KeepInstalled(now);

        while (_messages.TryTake(out var message)) HandleSafely(PageCommand.Parse(message));

        UpdatePower(now);

        if (now >= _nextLiveCheckAt)
        {
            SendLive(now);
            SyncLayout();
        }
        else if (HasLayoutOpenedOrClosed())
        {
            SyncLayout();
        }

        // One ask of Unity in a frame with no key going down, rather than one per key the panel listens for.
        var isAnyKeyDown = (_panelKey != KeyCode.None || _isOpen) && Input.anyKeyDown;

        // A key typed into a text box (a search, another mod's field) is the player's text, not the panel key.
        if (isAnyKeyDown && Hotkey.Fires(_panelKey != KeyCode.None, _isPanelKeyDown, IsTyping))
        {
            Toggle();

            return;
        }

        if (!_isOpen) return;

        if (isAnyKeyDown && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();

            return;
        }

        if (now >= _nextRefreshAt) PushView();
    }

    /// <summary>A power pass that throws must not cost the panel its frame; the failure is logged once.</summary>
    private void UpdatePower(float now)
    {
        try
        {
            _power.Update(now, _isInLayout);
        }
        catch (Exception ex)
        {
            if (!_hasReportedPowerFailure) _log($"power pass failed (reported once): {ex}");

            _hasReportedPowerFailure = true;
        }
    }

    /// <summary>One command that throws must not cost the rest of the frame its commands or the key checks.</summary>
    private void HandleSafely(PageCommand command)
    {
        try
        {
            Handle(command);
        }
        catch (Exception ex)
        {
            _log($"page command {command} failed: {ex}");
        }
    }

    private void Handle(PageCommand command)
    {
        switch (command)
        {
            case PageCommand.Toggle:
                Toggle();
                break;
            case PageCommand.Close:
                Close();
                break;
            case PageCommand.RepairAll:
                Press("repair all", () => DefenseRun.RepairAll(_game));
                break;
            case PageCommand.RepairRow repairRow:
                Press($"repair row {repairRow.Row}", () => DefenseRun.RepairRow(_game, repairRow.Row));
                break;
            case PageCommand.ClearBroken:
                Press("clear all broken", () => DefenseRun.ClearBroken(_game));
                break;
            case PageCommand.Repair repair:
                Press($"repair {repair.DefenseId}", () => DefenseRun.Repair(_game, repair.DefenseId));
                break;
            case PageCommand.Remove remove:
                Press($"remove {remove.DefenseId}", () => DefenseRun.Remove(_game, remove.DefenseId));
                break;
            case PageCommand.Reload reload:
                Press($"reload {reload.DefenseId}", () => DefenseRun.Reload(_game, reload.DefenseId));
                break;
            case PageCommand.ReloadAll:
                Press("reload all", () => DefenseRun.ReloadAll(_game));
                break;
            case PageCommand.Upgrade upgrade:
                Press($"upgrade {upgrade.DefenseId}", () => DefenseRun.Upgrade(_game, upgrade.DefenseId));
                break;
            case PageCommand.Install install:
                Press($"install {install.ConfigId} on {install.Square}", () => DefenseRun.Install(_game, install.Square, install.ConfigId));
                break;
            case PageCommand.Buy buy:
                PressAction($"buy {buy.Square}", () => DefenseRun.Buy(_game, buy.Square));
                break;
            case PageCommand.Move move:
                PressAction($"move {move.DefenseId} to {move.Square}", () => DefenseRun.Move(_game, move.DefenseId, move.Square));
                break;
            case PageCommand.Cancel cancel:
                PressAction($"cancel {cancel.Kind} {cancel.Id}", () => DefenseRun.Cancel(_game, cancel.Kind, cancel.Id));
                break;
            case PageCommand.Power power:
                PressPower(SettingScope.Defense, power.DefenseId, power.Mode);
                break;
            case PageCommand.PowerType powerType:
                PressPower(SettingScope.Type, powerType.DefenseId, powerType.Mode);
                break;
            case PageCommand.Target target:
                PressTarget(SettingScope.Defense, target.DefenseId, target.Priority);
                break;
            case PageCommand.TargetType targetType:
                PressTarget(SettingScope.Type, targetType.DefenseId, targetType.Priority);
                break;
            case PageCommand.Setting setting:
                ChangeSetting(setting.Change);
                break;
            case PageCommand.Focus focus:
                if (focus.IsTyping) _keyboard.Claim();
                else _keyboard.Release();
                break;
            case PageCommand.Ready:
                _keyboard.Release();
                _log("page script ready");
                _page.ForgetWords();
                _delta.Forget();
                _sentLive = null;
                _hasSentLayout = false;
                _nextLiveCheckAt = 0f;
                ReopenAfterReload();
                break;
            case PageCommand.NoScript:
                _delta.Forget();
                _page.Install();
                break;
            case PageCommand.Resend:
                _log("page asked for the whole view again");
                _delta.Forget();
                _shownView = "";

                if (_isOpen) PushView();

                break;
            case PageCommand.Unknown unknown:
                _log("page said: " + unknown.Text);
                break;
            default:
                throw new InvalidOperationException("unhandled page command " + command);
        }
    }

    /// <summary>
    /// Tells the page whether the player is at home, so the HUD button shows only where it has work (not in the prologue,
    /// not on an expedition), and which key opens the panel. Sent when that changes; a reloaded page starts blank, so its
    /// ready message has it sent again.
    /// </summary>
    private void SendLive(float now)
    {
        // On its own beat, a quarter second off the power pass and the page check, so their work never shares a frame
        // (see PowerSession and DefensePage); a long stall starts the beat again.
        _nextLiveCheckAt += RefreshSeconds;

        if (_nextLiveCheckAt <= now) _nextLiveCheckAt = now + RefreshSeconds;
        var where = _game.Locate();
        var isLive = Presence.ShowsButton(where);

        LogButtonChange(isLive, where);

        if (isLive == _sentLive) return;

        if (_page.Live(isLive, KeyName())) _sentLive = isLive;
    }

    /// <summary>
    /// Logged when the button's state changes, not when it is sent: a reloaded page or a failed send has it sent again
    /// without anything having changed.
    /// </summary>
    private void LogButtonChange(bool isLive, Where where)
    {
        if (isLive == _loggedLive) return;

        _loggedLive = isLive;
        _log($"HUD button {(isLive ? "shown" : "hidden")} ({where})");
    }

    /// <summary>
    /// Puts the bar on the game's Layout screen while that screen is up and takes it away after. Sent only when its view
    /// changed; a read that throws takes the bar away rather than leave it showing stale counts.
    /// </summary>
    private void SyncLayout()
    {
        var view = ReadLayoutView();

        if (_hasSentLayout && view == _sentLayout) return;
        if (!_page.Layout(view)) return;

        _hasSentLayout = true;
        _sentLayout = view;
    }

    /// <summary>
    /// Checked every frame, so the bar shows, with fresh counts, the frame Layout opens, and goes the frame it closes,
    /// rather than on the next one-second check.
    /// </summary>
    private bool HasLayoutOpenedOrClosed() => _isLayoutBarEnabled && _game.IsInLayout() != _wasInLayout;

    private string? ReadLayoutView()
    {
        try
        {
            _wasInLayout = _game.IsInLayout();

            // Where the player is costs a game read, so it is asked only while the bar could show.
            if (!_isLayoutBarEnabled || !_wasInLayout) return null;

            return LayoutBar.View(isEnabled: true, isInLayout: true, _game.Locate(), _read, GameLanguage.IsChinese());
        }
        catch (Exception ex)
        {
            if (!_hasReportedLayoutFailure) _log($"reading the defenses for the Layout bar failed (reported once): {ex}");

            _hasReportedLayoutFailure = true;

            return null;
        }
    }

    private string KeyName() => _panelKey == KeyCode.None ? "" : _panelKey.ToString();

    private void Toggle()
    {
        if (_isOpen) Close();
        else Open();
    }

    /// <summary>
    /// The view is read before anything is captured, so a failed read leaves the game's input alone. Away from home (the
    /// title screen, the prologue, an expedition) there is nothing to manage and the panel stays shut without a word.
    /// </summary>
    private void Open()
    {
        if (!TryReadView("open", out var view))
        {
            GiveUpOnFailedRead();

            return;
        }

        if (view == null) return;

        _isOpen = true;
        InputGate.Opened(WindowName);
        SendOpen(view);
        _log("panel opened");
    }

    /// <summary>
    /// The page keeps its rows and their drawn nodes while the panel is shut, so a reopen sends only the rows that
    /// changed since, like a refresh. A reloaded page has lost them, and its ready message forgets them here too.
    /// </summary>
    private void SendOpen(string view)
    {
        _shownView = view;

        if (_page.Open(_delta.Next(view))) _delta.Sent();
    }

    private void Close()
    {
        if (!_isOpen) return;

        _isOpen = false;
        _keyboard.Release();
        InputGate.Closed(WindowName);
        _page.Close();
    }

    /// <summary>
    /// Sends the view only when it changed, and then only the rows that changed, so an idle panel costs one read a
    /// second and nothing more. A read that
    /// throws shuts the panel, so the game gets its input back instead of a panel that can no longer update; so does
    /// leaving home, for an expedition or out of the game.
    /// </summary>
    private void PushView()
    {
        if (!TryReadView("refresh", out var view))
        {
            GiveUpOnFailedRead();

            return;
        }

        if (view == null)
        {
            Close();

            return;
        }

        if (view == _shownView) return;

        _shownView = view;

        if (_page.Show(_delta.Next(view))) _delta.Sent();
    }

    /// <summary>A reloaded web view starts with the panel shut, so a panel the game side thinks is open is drawn again.</summary>
    private void ReopenAfterReload()
    {
        if (!_isOpen) return;

        if (!TryReadView("reopen", out var view))
        {
            GiveUpOnFailedRead();

            return;
        }

        if (view == null)
        {
            Close();

            return;
        }

        SendOpen(view);
    }

    /// <summary>A result line, in the panel while it is open and as a toast otherwise; a failure shows as an error.</summary>
    private void Status(string message) => _page.Status(message, _isOpen, message == FailedStatus ? ToastKind.Error : ToastKind.Info);

    /// <summary>A panel that cannot read the defenses is shut rather than left holding the game's input.</summary>
    private void GiveUpOnFailedRead()
    {
        Close();
        Status(FailedStatus);
    }

    /// <summary>False when the read threw; otherwise the view JSON, or null when the player is not at home to manage it.</summary>
    private bool TryReadView(string reason, out string? view)
    {
        try
        {
            view = ReadView();

            return true;
        }
        catch (Exception ex)
        {
            _log($"reading the defenses for {reason} failed: {ex}");
            view = null;

            return false;
        }
    }

    private string? ReadView()
    {
        _nextRefreshAt = DefenseTicker.Now() + RefreshSeconds;

        return Presence.PanelView(_game.Locate(), _read, _power.Policy(), GameLanguage.IsChinese(), _config.Read(KeyName()), _targets.Policy());
    }

    /// <summary>
    /// A power or target button: its reply goes to the status line, which also frees the page's buttons, and the panel
    /// is redrawn so the button shows its new setting at once. A power switch follows on the next power pass.
    /// </summary>
    private void PressSetting(string what, Func<string> press)
    {
        string message;

        try
        {
            message = press();
            _log($"{what}: {message}");
        }
        catch (Exception ex)
        {
            message = FailedStatus;
            _log($"{what} failed: {ex}");
        }

        Status(message);

        if (_isOpen) PushView();
    }

    private void PressPower(SettingScope scope, long defenseId, PowerMode? mode) =>
        PressSetting($"power {scope} {defenseId} {mode?.ToString() ?? "none"}", () => _power.Press(scope, defenseId, mode));

    private void PressTarget(SettingScope scope, long defenseId, TargetPriority? priority) =>
        PressSetting($"target {scope} {defenseId} {priority?.ToString() ?? "none"}", () => _targets.Press(scope, defenseId, priority, (_read() as DefenseRead.Ready)?.Survey));

    /// <summary>A Settings tab change: saved to the config, applied at once, and the panel redrawn with it.</summary>
    private void ChangeSetting(SettingChange change)
    {
        string message;

        try
        {
            message = _config.Apply(change, GameLanguage.IsChinese());
            _log($"setting {change}: {message}");
        }
        catch (Exception ex)
        {
            message = FailedStatus;
            _log($"setting {change} failed: {ex}");
        }

        Status(message);

        if (_isOpen) PushView();
    }

    /// <summary>
    /// A press that buys, moves or cancels a plan, which only runs while LayoutActions is on. A page that still shows
    /// the buttons after the setting went off gets a status line saying so, which also frees its busy buttons.
    /// </summary>
    private void PressAction(string name, Func<DefenseOutcome> press) =>
        Press(name, () => _config.LayoutActions ? press() : new DefenseOutcome.ActionsOff());

    /// <summary>
    /// Runs one button press and shows what it did: in the panel's status line while it is open, as a toast otherwise.
    /// The panel and the Layout bar are redrawn straight after, so a queued badge or a new count shows without waiting
    /// for the next refresh.
    /// </summary>
    private void Press(string name, Func<DefenseOutcome> press)
    {
        string? message;

        try
        {
            _game.ForgetStock();

            var outcome = press();
            message = OutcomeMessage.Describe(outcome, isInLayout: _game.IsInLayout(), isChinese: GameLanguage.IsChinese());
            _log($"{name}: {outcome} -> {message ?? "(no message)"}");
        }
        catch (Exception ex)
        {
            message = FailedStatus;
            _log($"{name} failed: {ex}");
        }

        if (message != null) Status(message);
        if (_isOpen) PushView();

        SyncLayout();
    }
}
