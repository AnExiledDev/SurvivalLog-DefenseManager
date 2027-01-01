// Defense Manager's web half. Runs in Root.html, the document every game page iframe sits in. Draws the panel over
// all of them in the look the mods' windows share (ExiledLook): the home yard as a grid of squares, every defense as a
// list, a column beside them for what is picked or what needs doing, and tabs for power, targets and settings. Through Exiled's
// Toolkit's page API it also puts a button in the HUD's tool column (bottom left, above the phone and bag buttons),
// built like the game's buttons there so it reads as part of the game. While the game's Layout screen is up it adds a
// bar of buttons at the top of that screen, built like the buttons already on it. Talks to the plugin through the
// Toolkit's bridge ("slmod|defensemanager|<verb>") and is driven
// by window.__sldefense.
(function () {
  if (window.__sldefense) return;

  var PREFIX = 'slmod|defensemanager|';
  // The name the panel is handed to the Toolkit's UI size with, the same as the plugin's UiScale setting uses.
  var UI_SIZE_NAME = 'DefenseManager';
  var HUD_CLASS = 'dm-hud-btn';
  // Defense Manager's place in the HUD's tool column when Exiled's Toolkit lays it out in columns of four.
  var DOCK_ORDER = '40';
  var LAYOUT_ID = 'dm-layout';
  var LAYOUT_STYLE_ID = 'dm-layout-style';
  var BUSY_TIMEOUT_MS = 5000;
  var SVG_NS = 'http://www.w3.org/2000/svg';
  // A shield, drawn on the 24-unit grid the game's HUD icons use.
  var SHIELD_PATH = 'M12 2l8 3v6c0 5.25-3.4 9.74-8 11-4.6-1.26-8-5.75-8-11V5l8-3zm0 2.14L6 6.39V11c0 4.1 2.5 7.67 6 8.9 3.5-1.23 6-4.8 6-8.9V6.39l-6-2.25zM11 8h2v3h3v2h-3v3h-2v-3H8v-2h3z';
  var BOLT_PATH = 'M13 2L4 14h6l-1 8 9-12h-6z';
  var WRENCH_PATH = 'M21 6.5a5 5 0 0 1-6.6 4.7L6 19.6a2 2 0 0 1-2.8-2.8l8.4-8.4A5 5 0 0 1 17.5 3l-3 3 .6 2.9 2.9.6z';
  var LOCK_PATH = 'M7 11V8a5 5 0 0 1 10 0v3h1a1 1 0 0 1 1 1v8a1 1 0 0 1-1 1H6a1 1 0 0 1-1-1v-8a1 1 0 0 1 1-1h1zm2 0h6V8a3 3 0 0 0-6 0v3z';
  var AMMO_PATH = 'M12 2c2 1.6 3.5 4.4 3.5 7.5V17h-7V9.5C8.5 6.4 10 3.6 12 2zM8 18.5h8V22H8z';
  var UP_PATH = 'M12 3l8 8h-5v4H9v-4H4zM9 17h6v3H9z';
  var PLUS_PATH = 'M10.5 4h3v6.5H20v3h-6.5V20h-3v-6.5H4v-3h6.5z';
  var STATE_WORD = { broken: 'broken', damaged: 'damaged', intact: 'intact' };
  var STATE_TONE = { broken: 'bad', damaged: 'warn', intact: 'good' };
  var QUEUED_WORD = { repair: 'repairQueued', remove: 'removeQueued', upgrade: 'upgradeQueued' };
  // The modes in the order the panel lists them, by the names the plugin takes.
  var MODES = ['WaveOnly', 'Proximity', 'AlwaysOn', 'Default'];
  var MODE_WORD = { WaveOnly: 'modeWaveOnly', Proximity: 'modeProximity', AlwaysOn: 'modeAlwaysOn', Default: 'modeDefault' };
  // Who a defense attacks first, the same way.
  var TARGETS = ['Nearest', 'Crawlers', 'Biggest', 'Weakest', 'Fastest', 'Default'];
  var TARGET_WORD = { Nearest: 'targetNearest', Crawlers: 'targetCrawlers', Biggest: 'targetBiggest', Weakest: 'targetWeakest', Fastest: 'targetFastest', Default: 'modeDefault' };
  // The two settings a defense can have of its own or from its type. field: where a defense keeps it, and with "type"
  // behind it the press for the whole type. global: where the view keeps the default.
  var POWER = { field: 'power', global: 'global', tab: 'tabPower', names: MODES, words: MODE_WORD, note: 'powerNote', none: 'noPower', noneOwn: 'noneOwn' };
  var TARGET = { field: 'target', global: 'globalTarget', tab: 'tabTargets', names: TARGETS, words: TARGET_WORD, note: 'targetNote', none: 'noTargetTypes', noneOwn: 'noneOwnTarget' };
  // What the page sends for "no setting of its own" (PageCommand.NoMode).
  var NO_MODE = 'none';
  // The Settings tab's steppers, in the units and steps the plugin rounds to (SettingChange).
  var STEPS = {
    proximityrange: { step: 1, min: 1, max: 100 },
    crawlerdodge: { step: 0.05, min: 0, max: 1 },
    armoredcrawlerdodge: { step: 0.05, min: 0, max: 1 },
    attackrate: { step: 0.25, min: 0.25, max: 10 }
  };
  // Clicks the page answers itself: they change what the panel shows, not the game.
  var LOCAL = { tab: true, pick: true, row: true, cell: true, back: true, askbuy: true, nobuy: true, startmove: true, stopmove: true, askupgrade: true, noupgrade: true, filter: true };
  // The ones of those that leave the picked defense or square as it is.
  var KEEPS_PICK = { askbuy: true, nobuy: true, startmove: true, stopmove: true, askupgrade: true, noupgrade: true };
  var TABS = { yard: true, list: true, power: true, targets: true, settings: true };
  // How many cards the list of every defense starts with, and how many more come each time its end is near.
  var LIST_STEP = 40;
  var FIND_WAIT_MS = 150;
  // How a type's numbers read: a share, a time or a distance. The rest are plain numbers.
  var PERCENTS = { slowMove: true, slowAttack: true, lureChance: true, lightDamage: true };
  var SECONDS = { every: true, slowTime: true, burnTime: true };
  var METERS = { range: true, blastRange: true, lureRange: true, lightRange: true };
  // Lists that keep their scroll when the panel is drawn again.
  var SCROLLERS = ['dm-rlist', 'dm-plist', 'dm-yard', 'dm-dlist', 'dm-insp', 'dm-pcards', 'dm-stab'];
  // The plugin hands over the words in the game's language before every call (Texts.cs); English stands in until then.
  var ENGLISH = {
    listComma: ', ', twoSentences: '{0} {1}',
    broken: 'Broken', damaged: 'Damaged', intact: 'Intact', repairQueued: 'Repair queued', removeQueued: 'Removal queued',
    repairAll: 'Repair all ({0})', clearAll: 'Clear all broken ({0})', empty: 'No traps or barricades outside your home yet.',
    unmanaged: 'Not switched while broken or not working', repair: 'Repair', remove: 'Remove', escClose: 'Esc to close',
    tip: 'Repair or remove your outdoor defenses', defenseList: 'Defense list', defenseListKey: 'Defense list ({0})',
    title: 'Defense Manager', placed: '{0} placed, {1} of {2} squares are yours', placedOnly: '{0} placed', tabYard: 'Yard',
    tabPower: 'Power', tabTargets: 'Targets', tabSettings: 'Settings', house: 'House', hint: 'Click a defense, a row number or a square',
    window: 'Window', door: 'Door', road: 'Road side', offGridLabel: 'Not on the grid', legEmpty: 'Yours, empty',
    legBuy: 'Not yours yet (Survival Points)', needsRepair: 'Needs repair', shortOf: 'Not enough for every repair: {0}',
    queuedCount: '{0} queued', allGood: 'All good', nothingNeeds: 'Nothing needs repair.', back: 'Back',
    where: 'Row {0}, square {1}', offGrid: 'Not on the yard grid', condition: 'Condition', nothingToRepair: 'Nothing to repair',
    onNow: 'On now', offNow: 'Off now', sameAsType: 'Same as every {0} ({1})', row: 'Row {0}', againstHouse: 'Against the house',
    'rowsOut.one': '{0} row out from the house', rowsOut: '{0} rows out from the house',
    rowInfo: 'Defenses: {0}. Your squares: {1} of {2}.', 'rowPrice.one': 'The other squares cost {0} Survival Point each.',
    rowPrice: 'The other squares cost {0} Survival Points each.', rowPrices: 'The other squares cost {0} Survival Points each.',
    repairRow: 'Repair row {0} ({1})', emptySquare: 'Empty square', notYours: 'Not yours yet',
    buildHere: 'Build a defense here from the Layout screen.', installHere: 'Install a packed defense here:', install: 'Install',
    inYard: '{0} in the yard', inBank: '{0} in Package Bank', noPackages: 'No defense packages in the yard or in Package Bank.', 'unlockFor.one': 'Unlock it from the Layout screen for {0} Survival Point.',
    unlockFor: 'Unlock it from the Layout screen for {0} Survival Points.', unlockIt: 'Unlock it from the Layout screen.',
    'costs.one': 'It costs {0} Survival Point.', costs: 'It costs {0} Survival Points.', youHave: 'You have {0}.', buy: 'Buy', 'buyAsk.one': 'Spend {0} Survival Point on this square?',
    buyAsk: 'Spend {0} Survival Points on this square?',
    cancel: 'Cancel', move: 'Move', moveHint: 'Click one of your squares to move {0} there.', stopMoving: 'Stop moving',
    movePlanned: 'A move is planned already. Cancel it under Planned to pick a new square.', planned: 'Planned',
    planInstall: 'Install {0} on row {1}, square {2}', planMove: 'Move {0} to row {1}, square {2}', legPlan: 'Planned install or move',
    everyType: 'Every {0}', global: 'Global ({0})', ownList: 'Set on their own', followType: 'Follow the type',
    noneOwn: 'None. Click a defense on the Yard tab to give it its own mode.', noPower: 'No powered defenses yet.',
    powerNote: 'Wave only: on during waves and while zombies are at the base. Proximity: on while a zombie is in range. Always on: never turns off. Default: the mod leaves it alone.',
    modeWaveOnly: 'Wave only', modeProximity: 'Proximity', modeAlwaysOn: 'Always on', modeDefault: 'Default',
    setControls: 'Controls', setCombat: 'Combat', setKey: 'Open the panel', setKeyDesc: 'Key that opens and closes this window.',
    keyNone: 'None', setLayout: 'Layout screen buttons',
    setLayoutDesc: 'Show Repair all, Clear all broken and Defense list on the Layout screen.',
    setActions: 'Buy and move from the panel',
    setActionsDesc: 'Buy yard squares, move defenses and cancel planned installs and moves from the Yard tab. Installs and moves go in the same plan queue as on the Layout screen.',
    targetNote: 'Who a defense attacks first when more than one zombie is in range. Biggest first goes by full health, Weakest first by the health a zombie has left. Default: the game picks, and a gun goes by the button in its own menu. A zombie you mark for a gun by hand always goes first.',
    noTargetTypes: 'No defenses that can choose a target yet.', noneOwnTarget: 'None. Click a defense on the Yard tab to choose its targets.',
    targetNearest: 'Nearest first', targetCrawlers: 'Crawlers first', targetBiggest: 'Biggest first', targetWeakest: 'Weakest first', targetFastest: 'Fastest first',
    setTarget: 'Default target', setTargetDesc: 'Who defenses with no target setting of their own attack first.',
    setMode: 'Default power mode', setModeDesc: 'The mode for powered defenses that have no setting of their own.',
    setRange: 'Proximity range', setRangeDesc: 'How close a zombie must come to turn a Proximity defense on, 1 to 100 meters.',
    meters: '{0} m', setCrawler: 'Crawler dodge chance',
    setCrawlerDesc: 'Chance a Crawler Zombie dodges a hit from the Mechanical Chainsaw or the High-Speed Chainsaw. In the base game it\'s 100%.',
    setArmored: 'Armored crawler dodge chance',
    setArmoredDesc: 'Chance an Armored Crawler Zombie dodges a hit from the Mechanical Chainsaw or the High-Speed Chainsaw. In the base game it\'s 100%.',
    setRate: 'Device attack rate', setRateDesc: 'How often defense devices strike, 0.25 to 10.',
    setWaves: 'Work during waves', setWavesDesc: 'Repair, remove, install and move defenses while a zombie wave is on. Without this, they wait until the wave ends.',
    setUnlocks: 'Unlocks', setDoors: 'Door upgrades from day one',
    setDoorsDesc: 'Advanced Repair and Advanced Reinforce on doors, with their recipes, from the first day of a story run. The base game gives them on days 2 and 5.',
    setWindows: 'Window upgrades from day one',
    setWindowsDesc: 'Advanced Repair, Advanced Reinforce and Reinforce Window on windows, with their recipes, from the first day of a story run. The base game gives them on days 13 and 14.',
    setForts: 'Reinforce Fortifications from day one',
    setFortsDesc: 'Reinforce Fortifications on doors and windows, with its recipe, from the first day of a story run. The base game gives it on day 54.',
    keyClose: '{0} or Esc to close', noSettings: 'Settings are not available right now.',
    tabList: 'All defenses', lowAmmo: 'Low on ammo', poweredOn: 'Powered on', points: 'Survival Points',
    search: 'Search defenses', all: 'All', queuedChip: 'Queued', powered: 'Uses power',
    canUpgradeChip: 'Can be upgraded', noMatch: 'No defenses match.', ammo: 'Ammo and fuel',
    reloadAll: 'Reload all ({0})', reload: 'Reload', reloadQueued: 'Reload queued', upgradeQueued: 'Upgrade queued',
    full: 'Full', lowCount: 'Low on ammo or fuel: {0}', upgrade: 'Upgrade', upgradesTo: 'Upgrades to',
    upgradeAsk: 'Use these materials for the upgrade?', stats: 'Stats', level: 'Level {0}', onCount: '{0} of {1} on',
    seconds: '{0} s', stat_damage: 'Damage', stat_burst: 'Shots per burst', stat_every: 'Time between attacks',
    stat_range: 'Range', stat_targets: 'Zombies hit at once', stat_counter: 'Damage to zombies that hit it',
    stat_slowMove: 'Slows walking by', stat_slowAttack: 'Slows attacks by', stat_slowTime: 'Slowed for',
    stat_burn: 'Burn damage per second', stat_burnTime: 'Burns for', stat_blast: 'Blast damage',
    stat_blastRange: 'Blast radius', stat_zoneDamage: 'Damage per second', stat_lureRange: 'Lures zombies within',
    stat_lureChance: 'Chance to lure', stat_lureMax: 'Zombies lured at once', stat_lightRange: 'Light range',
    stat_lightDamage: 'Extra damage to lit zombies', stat_holds: 'Can hold', stat_powerPerHit: 'Power per hit'
  };

  var state = { data: emptyData(), isOpen: false, isLive: false, key: '', layout: null, tab: 'yard', filter: 'all', query: '', limit: LIST_STEP, sel: null, row: null, cell: null, moving: null, asking: null, upgrading: null, isTopWanted: false };
  var ui = null;
  var isBusy = false;
  var busyTimer = 0;
  var layoutVersion = 0;
  var hasReportedHudPlaced = false;
  var hasReportedLayoutPlaced = false;

  // The Toolkit's page API (window.ExiledToolkit). The game can run its script after this one, so this stays null
  // until it has; the HUD button, the Layout bar and the messages to the plugin start then.
  var etk = null;
  // The shield button in the HUD's tool column. The Toolkit keeps it there and writes changes into it in place.
  var hud = null;
  // The Toolkit's watch on the game's Layout page, which hands it to placeLayoutBar.
  var layoutPages = null;

  function emptyData() {
    return { note: null, locked: null, repairAll: 0, clearAll: 0, materials: [], defenses: [], yard: null, global: null, settings: null, points: null, buy: {}, plans: [], kinds: [], supplies: [], reloadAll: 0 };
  }

  function say(key) {
    var words = window.__sldefenseWords || ENGLISH;

    // A count (Texts.PageCounts) takes the line for its number, which goes first.
    if (words[key + '.one'] !== undefined && window.ExiledText) {
      return window.ExiledText.countNamed.apply(null, [words, key, Number(arguments[1])].concat(Array.prototype.slice.call(arguments, 2)));
    }

    var text = words[key] || ENGLISH[key] || key;
    var args = arguments;

    if (args.length < 2) return text;

    return text.replace(/\{(\d+)\}/g, function (match, index) {
      var at = Number(index) + 1;

      return at < args.length ? String(args[at]) : match;
    });
  }

  // Through the Toolkit's bridge. Nothing goes before its page API is there; the page says it is ready once it is.
  function send(message) {
    if (etk) etk.send(PREFIX, message);
  }

  // The game keeps the web view's keyboard off, so the plugin turns it on while a text box has focus.
  function typing(box) {
    if (state.typing === box) return;

    state.typing = box;
    send('focus|' + (box ? '1' : '0'));
  }

  // One press at a time: a double click would otherwise ask twice. Every press is answered by a status line, which
  // frees the buttons; the timer frees them anyway if that answer never comes.
  function sendAction(message) {
    if (isBusy) return;

    isBusy = true;
    clearTimeout(busyTimer);
    busyTimer = setTimeout(clearBusy, BUSY_TIMEOUT_MS);
    send(message);
  }

  function clearBusy() {
    isBusy = false;
    clearTimeout(busyTimer);
  }

  // The look the mods' windows share. It travels ahead of this script (DefensePage).
  function look() {
    return window.ExiledLook;
  }

  function el(tag, className, text) {
    var node = document.createElement(tag);

    if (className) node.className = className;
    if (text != null) node.textContent = text;

    return node;
  }

  function add(parent) {
    for (var i = 1; i < arguments.length; i++) {
      if (arguments[i]) parent.appendChild(arguments[i]);
    }

    return parent;
  }

  // Marks anything as clickable: a click on it or inside it does this action.
  function act(node, action, args) {
    node.setAttribute('data-act', action);

    if (args != null) node.setAttribute('data-args', String(args));

    return node;
  }

  function button(text, action, args, isEnabled, extraClass) {
    var node = act(el('button', 'ex-btn' + (extraClass ? ' ' + extraClass : ''), text), action, args);

    if (!isEnabled) node.disabled = true;

    return node;
  }

  // Each icon is built once and copied after that.
  var icons = {};

  function svg(path, className) {
    var name = path + '|' + (className || 'dm-svg');
    var made = icons[name];

    if (!made) {
      made = document.createElementNS(SVG_NS, 'svg');

      var shape = document.createElementNS(SVG_NS, 'path');

      made.setAttribute('viewBox', '0 0 24 24');
      made.setAttribute('class', className || 'dm-svg');
      shape.setAttribute('d', path);
      shape.setAttribute('fill', 'currentColor');
      made.appendChild(shape);
      icons[name] = made;
    }

    return made.cloneNode(true);
  }

  // A button with an icon before its words.
  function iconButton(path, text, action, args, isEnabled, className) {
    var node = act(el('button', className + ' dm-ib'), action, args);

    if (!isEnabled) node.disabled = true;

    return add(node, svg(path), el('span', '', text));
  }

  // Only what the shared look (ExiledLook, the ex- classes) does not have: the yard grid and this window's sizes. Flat
  // colours, because the game's page draws slowly.
  var CSS = [
    '#dm-root{z-index:2147483000;display:none}',
    '.dm-plate{width:min(1600px,96vw);height:min(880px,94vh)}',
    '.dm-svg{width:16px;height:16px;flex:none}',
    '.dm-tabs{padding:0 8px;border-bottom:1px solid #ffffff1c}',
    '.dm-tabs .ex-tab{flex:none;min-width:130px}',
    '.dm-body{flex:1;min-height:0;display:flex}',
    '.dm-ic{flex:none;display:inline-flex;align-items:center;justify-content:center;overflow:hidden;color:#a9a196;font-weight:700}',
    '.dm-ic img{width:100%;height:100%;object-fit:contain}',
    '.dm-i18{width:20px;height:20px;font-size:11px}',
    '.dm-i30{width:36px;height:36px;font-size:13px}',
    '.dm-i56{width:48px;height:48px;font-size:18px}',
    '.dm-i72{width:76px;height:76px;padding:8px;border-radius:14px;background:#0f0c0a;font-size:24px}',
    '.dm-ib{display:inline-flex;align-items:center;justify-content:center;gap:6px}',
    '.dm-wide{width:100%}',
    // ----- The yard -----
    '.dm-yard{padding:10px 14px 12px 12px;display:flex;flex-direction:column}',
    '.dm-ytop{display:flex;align-items:baseline;gap:12px;margin-bottom:6px}',
    '.dm-hint{margin-left:auto}',
    '.dm-hint.dm-moving{color:#74d162;font-weight:700}',
    '.dm-wall,.dm-grid{display:grid;column-gap:4px;flex:none}',
    '.dm-wall{height:26px;margin-bottom:8px;border-bottom:3px solid #c9a46a;border-radius:6px 6px 0 0;background:#2c251e}',
    '.dm-wf{grid-row:1;align-self:end;height:20px;border-radius:5px 5px 0 0;font-size:11px;line-height:20px;text-align:center;overflow:hidden;white-space:nowrap}',
    '.dm-wf.dm-window{background:#40372d;color:#d9cfc0}',
    '.dm-wf.dm-door{background:#c9a46a;color:#17110a;font-weight:700}',
    '.dm-grid{row-gap:4px}',
    '.dm-rlab{display:flex;align-items:center;justify-content:center;position:relative;border-radius:6px;color:#d9cfc0;font-size:14px;font-weight:700;cursor:pointer}',
    '.dm-rlab:hover{background:#352d25}',
    '.dm-rlab.dm-none{color:#6f675c}',
    '.dm-rlab.dm-on{background:#ffc933;color:#17110a}',
    '.dm-rlab i{position:absolute;top:0;right:-2px;min-width:15px;padding:0 3px;border-radius:8px;background:#ff6b57;color:#17110a;font-size:10px;font-style:normal;line-height:15px;text-align:center}',
    // A square cell without aspect-ratio: its padding is a share of its width, so it is as tall as it is wide.
    '.dm-cell{position:relative;height:0;padding-bottom:calc(100% - 4px);border:2px solid transparent;border-radius:7px;cursor:pointer}',
    '.dm-in{position:absolute;inset:0;display:flex;align-items:center;justify-content:center}',
    '.dm-cell.dm-buy{background:#1c1713}',
    '.dm-price{color:#7d7468;font-size:11px}',
    '.dm-cell.dm-can .dm-price{color:#c9a46a}',
    '.dm-cell.dm-empty{background:#352d25}',
    '.dm-cell.dm-def{border-color:#5a5650;background:#0f0c0a}',
    '.dm-cell.dm-s-damaged{border-color:#ffb02e}',
    '.dm-cell.dm-s-broken{border-color:#ff6b57;background:#3a1a14}',
    '.dm-cell.dm-s-broken img,.dm-ghost{opacity:.45}',
    '.dm-cell.dm-q{border-color:#64b5f6}',
    '.dm-cell.dm-plan{border:2px dashed #64b5f6}',
    '.dm-cell.dm-inrow{background-color:#51442f}',
    '.dm-cell.dm-target{border-color:#4f8e43}',
    '.dm-cell:hover{border-color:#ffd968}',
    '.dm-cell.dm-sel{outline:2px solid #fff;z-index:1}',
    '.dm-cell.dm-gap{cursor:default;pointer-events:none;background:none;border-color:transparent}',
    '.dm-ci{width:80%;height:80%;font-size:14px}',
    '.dm-cell .ex-bar{position:absolute;left:3px;right:3px;bottom:2px}',
    '.dm-cell i.dm-mk{position:absolute;width:13px;height:13px}',
    '.dm-mk .dm-svg{display:block;width:100%;height:100%}',
    '.dm-cell .dm-pw{top:1px;right:1px;color:#6f675c}',
    '.dm-cell.dm-on .dm-pw{color:#ffc933}',
    '.dm-cell .dm-qd{top:1px;left:1px;color:#64b5f6}',
    '.dm-cell .dm-am{bottom:6px;right:1px;color:#ffb02e}',
    '.dm-other{display:flex;align-items:center;gap:6px;flex-wrap:wrap;margin-top:12px}',
    '.dm-other .dm-cell{width:50px;padding-bottom:46px}',
    '.dm-road{margin-top:8px;padding-top:4px;border-top:2px dashed #40372d;text-align:right}',
    '.dm-legend{display:flex;flex-wrap:wrap;gap:6px 18px;margin-top:auto;padding-top:12px}',
    '.dm-legend>span{display:flex;align-items:center;gap:6px}',
    '.dm-lg{width:14px;height:14px;border:2px solid transparent;border-radius:4px}',
    '.dm-lg.dm-damaged{border-color:#ffb02e}',
    '.dm-lg.dm-broken{border-color:#ff6b57;background:#3a1a14}',
    '.dm-lg.dm-queued{border-color:#64b5f6}',
    '.dm-lg.dm-empty{background:#352d25}',
    '.dm-lg.dm-buy{border:1px solid #40372d;background:#1c1713}',
    '.dm-lg.dm-plan{border:2px dashed #64b5f6}',
    '.dm-legend .dm-low,.dm-supply .dm-low{color:#ffb02e}',
    // ----- The column on the right -----
    '.dm-side{width:390px;gap:8px;padding:12px 6px 10px 14px}',
    '.dm-side::-webkit-scrollbar{width:6px}',
    '.dm-side::-webkit-scrollbar-thumb{background:#5a4d3e;border-radius:3px}',
    '.dm-side>*{margin-right:8px}',
    '.dm-side>.ex-scroll{margin-right:0}',
    '.dm-stack{display:flex;flex-direction:column;gap:10px}',
    '.dm-stack>*{flex:none}',
    '.dm-lock{flex:none;padding:8px 12px;border-radius:8px;background:#51442f;color:#ffd968}',
    '.dm-chips{display:flex;flex-wrap:wrap;gap:4px 12px}',
    '.dm-chip{display:inline-flex;align-items:center;gap:5px;color:#d9cfc0;font-size:12px}',
    '.dm-chip b{color:#f4efe6;font-size:13px}',
    '.dm-chip.dm-short b{color:#ff8a78}',
    '.dm-rlist{display:flex;flex-direction:column;gap:4px}',
    '.dm-rlist>*{flex:none}',
    '.dm-plist{display:flex;flex-direction:column;gap:4px;max-height:168px;overflow-y:auto}',
    '.dm-rrow{align-items:flex-start;padding:8px}',
    '.dm-rrow>.ex-btn,.dm-rrow>.ex-pill{align-self:center}',
    '.dm-nm{flex:1;min-width:0;display:flex;flex-direction:column;gap:4px}',
    '.dm-nm small{font-size:12px}',
    '.dm-nm small:not(.ex-good){color:#a9a196}',
    '.dm-why{color:#ffb02e;font-size:12px}',
    '.dm-sfoot{display:flex;align-items:center;gap:8px;flex:none}',
    '.dm-calm{display:flex;align-items:center;gap:12px;flex:none;padding:12px;border-radius:10px;background:#211b16}',
    '.dm-calm .dm-svg{width:36px;height:36px;color:#74d162}',
    '.dm-calm b{display:block;font-size:15px}',
    '.dm-back{align-self:flex-start}',
    '.dm-ihd{display:flex;align-items:center;gap:12px}',
    '.dm-ihd .ex-pill{margin:4px 4px 0 0}',
    '.dm-rbig{width:56px;height:56px;flex:none;display:flex;align-items:center;justify-content:center;border-radius:12px;background:#0f0c0a;color:#ffc933;font-size:24px;font-weight:700}',
    '.dm-rbig .dm-svg{width:24px;height:24px}',
    '.dm-hpl{display:flex;align-items:center;gap:6px;margin-bottom:5px;color:#d9cfc0}',
    '.dm-hpl b{margin-left:auto;color:#f4efe6}',
    '.dm-tall .ex-bar{height:8px;border-radius:4px}',
    '.dm-acts{display:flex;flex-wrap:wrap;gap:6px}',
    '.dm-acts>.ex-go,.dm-acts>.ex-btn{flex:1 1 auto}',
    '.dm-acts>.ex-btn{height:34px}',
    '.dm-desc{margin:0;color:#d9cfc0;line-height:1.5}',
    '.dm-box{display:flex;flex-direction:column;gap:8px;padding:10px;border-radius:10px;background:#211b16}',
    '.dm-stats{display:grid;grid-template-columns:1fr auto;gap:4px 12px}',
    '.dm-stats span{color:#d9cfc0}',
    '.dm-stats b{text-align:right}',
    '.dm-stats b.dm-b{display:inline}',
    '.dm-opts{display:flex;flex-direction:column;gap:4px}',
    '.dm-opts .ex-btn{height:auto;min-height:30px;padding:5px 10px;text-align:left;font-weight:400;white-space:normal}',
    '.dm-opts .ex-btn.on{font-weight:700}',
    // ----- Every defense -----
    '.dm-filters{display:flex;align-items:center;flex-wrap:wrap;gap:8px;flex:none}',
    '.dm-filters .ex-find{width:240px;margin:0}',
    '.dm-filters .ex-chips{flex:0 1 auto;min-width:0}',
    '.dm-group{display:flex;flex-direction:column;gap:12px;padding-bottom:12px}',
    '.dm-cards{display:grid;grid-template-columns:repeat(auto-fill,minmax(290px,1fr));gap:8px}',
    '.dm-card{display:flex;flex-direction:column;gap:7px}',
    '.dm-ctop{display:flex;align-items:center;flex-wrap:wrap;gap:6px 10px}',
    '.dm-ctop>.dm-nm{flex:1 1 118px}',
    '.dm-supply{display:flex;align-items:center;gap:6px;color:#a9a196;font-size:12px}',
    '.dm-supply .ex-bar{flex:1}',
    '.dm-cfoot{display:flex;justify-content:flex-end;gap:6px;margin-top:auto}',
    // ----- Power -----
    '.dm-ptab{flex:1;min-width:0;min-height:0;display:flex;flex-direction:column;gap:10px;padding:12px}',
    '.dm-pcards{display:grid;grid-template-columns:repeat(auto-fill,minmax(500px,1fr));gap:10px;align-content:start}',
    '.dm-ptype{display:flex;flex-direction:column;gap:9px}',
    '.dm-ptype .dm-ihd .ex-pill{margin:0 0 0 auto}',
    '.dm-seg{display:flex;flex-wrap:wrap;gap:4px}',
    '.dm-seg .ex-btn{flex:1 1 auto;font-weight:400}',
    '.dm-seg .ex-btn.on{font-weight:700}',
    '.dm-orow b{color:#ffc933}',
    // ----- Settings -----
    '.dm-stab{padding:12px}',
    '.dm-sgrid{display:grid;grid-template-columns:1fr 1fr;gap:20px}',
    '.dm-col{display:flex;flex-direction:column;gap:6px;min-width:0}',
    '.dm-set{gap:14px;padding:9px 12px;background:#211b16}',
    '.dm-lbl{flex:1;min-width:0}',
    '.dm-lbl b{display:block;font-size:14px}',
    '.dm-lbl small{display:block;margin-top:2px;color:#a9a196;font-size:12px}',
    '.dm-set .dm-seg{flex:none;max-width:55%;justify-content:flex-end}',
    '.dm-kbd{padding:3px 12px;border-radius:6px;background:#40372d;font-weight:700}',
    '.dm-set .ex-step b{min-width:52px}',
    '@media (max-width:1400px){.dm-side{width:340px}.dm-pcards{grid-template-columns:repeat(auto-fill,minmax(420px,1fr))}.dm-cards{grid-template-columns:repeat(auto-fill,minmax(250px,1fr))}}',
    // On a short screen the repair list has no room of its own, so the whole column scrolls.
    '@media (max-height:850px){.dm-side{overflow-y:auto}.dm-side>.dm-rlist,.dm-side>.dm-plist{flex:none;max-height:none;overflow:visible;margin-right:8px}}'
  ].join('\n');

  function build() {
    if (ui && document.body.contains(ui.root)) return;

    var root = el('div', 'ex-mask ex-ui');
    root.id = 'dm-root';
    var plate = el('div', 'ex-win dm-plate unity-interactive');
    var head = el('div', 'ex-head');
    var tabs = el('div', 'ex-tabs dm-tabs');
    var body = el('div', 'dm-body');
    var foot = el('div', 'ex-foot');
    var status = el('div', 'ex-say');
    var keys = el('div');

    add(foot, status, keys);
    add(plate, head, tabs, body, foot);
    root.appendChild(plate);

    document.body.appendChild(root);
    root.addEventListener('click', onClick);
    root.addEventListener('input', onInput);
    root.addEventListener('focusin', function (e) { typing(e.target.tagName === 'INPUT' ? e.target : null); });
    root.addEventListener('focusout', function () { typing(null); });
    // Clicks inside the plate must not reach the game pages underneath; the mask itself closes nothing on purpose.
    root.addEventListener('mousedown', function (e) { e.stopPropagation(); });
    // A broken icon path swaps to the first-letter placeholder; error events do not bubble, so capture them.
    root.addEventListener('error', function (e) {
      var img = e.target;

      if (img && img.tagName === 'IMG' && img.parentNode) img.parentNode.textContent = img.getAttribute('data-letter') || '?';
    }, true);

    ui = { root: root, plate: plate, head: head, tabs: tabs, body: body, status: status, keys: keys };

    if (etk) dressPanel();
  }

  // The panel's style, and the player's UI size from the Toolkit. The full-screen mask always fills the screen, so the
  // window on it is what must fit. A panel drawn before the Toolkit arrived gets both when it does; the style outlives
  // a lost panel root, and the Toolkit adds it only once.
  function dressPanel() {
    look().dress(document);
    etk.addStyle(document, 'dm-style', CSS);
    etk.size(ui.root, { mod: UI_SIZE_NAME, fit: ui.plate });
  }

  // The search box. It waits for a short stop in the typing, so a word is one redraw and not one per letter.
  var findTimer = 0;

  function onInput(e) {
    if (!e.target.getAttribute || e.target.getAttribute('data-find') == null) return;

    var value = e.target.value;

    clearTimeout(findTimer);
    findTimer = setTimeout(function () {
      state.query = value;
      state.limit = LIST_STEP;
      render();
    }, FIND_WAIT_MS);
  }

  function onClick(e) {
    var target = e.target.closest('[data-act]');

    if (!target) return;

    e.stopPropagation();

    if (target.disabled) return;

    var action = target.getAttribute('data-act');
    var args = target.getAttribute('data-args');

    // While a defense is being moved, a square or a defense on the grid is where it goes, not something to pick.
    if (state.moving != null && (action === 'cell' || action === 'pick')) {
      moveTo(action === 'cell' ? args : placeKey(byId(args)), action === 'pick' ? args : null);
      render();

      return;
    }

    if (LOCAL[action]) {
      choose(action, args);
      render();

      return;
    }

    // Opening or shutting the panel gets no status line back, so it must not hold the buttons busy.
    if (action === 'close' || action === 'toggle') {
      send(action);

      return;
    }

    // A buy or an upgrade that went out leaves the question behind; the redrawn column says how it went.
    if ((action === 'buy' || action === 'upgrade') && !isBusy) {
      state.asking = null;
      state.upgrading = null;
      sendAction(action + '|' + args);
      render();

      return;
    }

    sendAction(args ? action + '|' + args : action);
  }

  // What the right column shows: a defense, a row, a square, or with none of those picked what needs doing. A second
  // click on what is already picked lets it go. Asking before a buy or an upgrade, moving a defense and the list's chips keep what is picked.
  function choose(action, args) {
    if (action === 'askbuy') state.asking = state.cell;
    if (action === 'nobuy') state.asking = null;
    if (action === 'startmove') state.moving = args;
    if (action === 'stopmove') state.moving = null;
    if (action === 'askupgrade') state.upgrading = args;
    if (action === 'noupgrade') state.upgrading = null;
    if (KEEPS_PICK[action]) return;

    if (action === 'filter') {
      state.filter = args;
      state.limit = LIST_STEP;

      return;
    }

    var was = { sel: state.sel, row: state.row, cell: state.cell };

    state.sel = null;
    state.row = null;
    state.cell = null;
    state.moving = null;
    state.asking = null;
    state.upgrading = null;
    state.isTopWanted = true;

    if (action === 'tab') state.tab = args;
    if (action === 'pick' && was.sel !== args) state.sel = args;
    if (action === 'row' && was.row !== Number(args)) state.row = Number(args);
    if (action === 'cell' && was.cell !== args) state.cell = args;
  }

  // The square clicked while moving. The defense itself lets the move go; a defense off the grid is nowhere to go. The
  // plugin answers every other square, and says why when it is not one the defense can go to.
  function moveTo(key, clickedId) {
    var at = key ? key.split(':').map(Number) : null;
    var square = at ? squareAt(at[0], at[1]) : null;

    if (clickedId === state.moving) {
      state.moving = null;

      return;
    }

    if (!square || isBusy) return;

    var id = state.moving;

    state.moving = null;
    sendAction('move|' + id + '|' + square.n);
  }

  function placeKey(defense) {
    return defense && isOnGrid(defense) ? defense.row + ':' + defense.col : null;
  }

  function icon(item, sizeClass) {
    var box = el('span', 'dm-ic ' + sizeClass);
    var letter = String(item.name || '?').charAt(0).toUpperCase();

    if (item.icon) {
      var img = el('img');
      img.setAttribute('data-letter', letter);
      img.src = item.icon;
      box.appendChild(img);
    } else {
      box.textContent = letter;
    }

    return box;
  }

  function track(defense) {
    return bar(defense.max > 0 ? defense.cur / defense.max : 0, STATE_TONE[defense.state]);
  }

  function supplyBar(supply) {
    return bar(supply.max > 0 ? supply.left / supply.max : 0, supply.low ? 'warn' : '');
  }

  function bar(share, tone) {
    var node = add(el('div', 'ex-bar' + (tone && tone !== 'good' ? ' ' + tone : '')), el('i'));

    look().bar(node, share);

    return node;
  }

  // ===== What the view says =====

  function defenses() {
    return state.data.defenses || [];
  }

  function byId(id) {
    return looked().ids[id] || null;
  }

  // What the drawing looks up per square and per row, worked out once per view instead of once per square: the square
  // at each place, the defense drawn there (the worst off when more than one stands there, the first of those on a
  // tie), each row's owned squares, defenses and waiting defenses, the first defense with each id, the defenses off the
  // grid, the ones waiting for repair worst first, and the defenses with a move planned. A defense on several squares
  // is drawn on each of them and waits once in each row it reaches.
  var lookup = null;

  function looked() {
    var data = state.data;

    if (lookup && lookup.data === data) return lookup;

    var found = {
      data: data, squares: Object.create(null), worst: Object.create(null), owned: Object.create(null), waiting: Object.create(null), ids: Object.create(null),
      plans: Object.create(null), rows: Object.create(null), moves: Object.create(null), rowFacts: Object.create(null), offGrid: [], needing: [], low: [], kinds: Object.create(null), queued: 0, ownedCount: 0, damaged: 0, broken: 0,
      on: 0, powered: 0, supplied: 0, types: {}, groups: null, groupsBy: null, shownCount: 0
    };
    var list = squares();
    var all = defenses();
    var planned = plans();
    var i;

    (data.kinds || []).forEach(function (kind) { found.kinds[kind.type] = kind; });

    for (i = 0; i < planned.length; i++) {
      var plan = planned[i];

      if (plan.kind === 'move') found.moves[plan.id] = true;
      if (plan.r != null && plan.c != null && !((plan.r + ':' + plan.c) in found.plans)) found.plans[plan.r + ':' + plan.c] = plan;
    }

    for (i = 0; i < list.length; i++) {
      var square = list[i];
      var at = square.r + ':' + square.c;

      if (!(at in found.squares)) found.squares[at] = square;

      if (square.own) {
        found.owned[square.r] = true;
        found.ownedCount++;
      }
    }

    for (i = 0; i < all.length; i++) {
      var defense = all[i];

      if (!(defense.id in found.ids)) found.ids[defense.id] = defense;
      if (needsRepair(defense)) found.needing.push(defense);
      if (defense.queued || isReloading(defense)) found.queued++;
      if (defense.state === 'damaged') found.damaged++;
      if (defense.state === 'broken') found.broken++;
      if (defense.supply) found.supplied++;
      if (isLow(defense)) found.low.push(defense);

      if (defense.power) {
        found.powered++;

        if (defense.power.on) found.on++;
      }

      if (!isOnGrid(defense)) {
        found.offGrid.push(defense);

        continue;
      }

      var places = placesOf(defense);
      var counted = Object.create(null);

      for (var p = 0; p < places.length; p++) {
        var place = places[p];
        var worst = found.worst[place];
        var row = Number(place.split(':')[0]);

        if (!worst || ratio(defense) < ratio(worst)) found.worst[place] = defense;
        if (needsRepair(defense) && !counted[row]) found.waiting[row] = (found.waiting[row] || 0) + 1;
        if (!counted[row]) (found.rows[row] = found.rows[row] || []).push(defense);

        counted[row] = true;
      }
    }

    found.needing = worstFirst(found.needing);
    lookup = found;

    return found;
  }

  // Damaged and not yet queued for anything: what Repair all would take on.
  function needsRepair(defense) {
    return defense.state !== 'intact' && !defense.queued;
  }

  function isReloading(defense) {
    return !!(defense.supply && defense.supply.queued);
  }

  // Low on ammo or fuel, and nobody on the way to fill it yet.
  function isLow(defense) {
    return !!(defense.supply && defense.supply.low && !defense.supply.queued) && defense.queued !== 'remove';
  }

  function needsReload(defense) {
    return !!defense.supply && !defense.supply.full && !defense.supply.queued && !defense.queued;
  }

  function kindOf(type) {
    return looked().kinds[type] || null;
  }

  function worstFirst(list) {
    return list.slice().sort(function (a, b) { return ratio(a) - ratio(b); });
  }

  function ratio(defense) {
    return defense.max > 0 ? defense.cur / defense.max : 0;
  }

  function isOnGrid(defense) {
    return state.data.yard != null && defense.row != null && defense.col != null;
  }

  // Every square a defense covers as "row:column", the one it was placed on first. Since 1.2 some defenses cover more
  // than one square.
  function placesOf(defense) {
    return [defense.row + ':' + defense.col].concat(defense.more || []);
  }

  function where(defense) {
    return isOnGrid(defense) ? say('where', defense.row, defense.col) : say('offGrid');
  }

  function isLocked() {
    return !!state.data.locked;
  }

  function squares() {
    return state.data.yard ? state.data.yard.squares : [];
  }

  function squareAt(row, col) {
    return looked().squares[row + ':' + col] || null;
  }

  // The defense drawn on a square: the worst off when more than one stands there.
  function defenseAt(row, col) {
    return looked().worst[row + ':' + col] || null;
  }

  // Buying squares, moving defenses and the plan queue show only with the LayoutActions setting on.
  function isActionsOn() {
    return !!(state.data.settings && state.data.settings.actions);
  }

  function plans() {
    return isActionsOn() ? state.data.plans || [] : [];
  }

  function planAt(row, col) {
    return looked().plans[row + ':' + col] || null;
  }

  function hasMovePlanned(defense) {
    return !!looked().moves[defense.id];
  }

  // What the row panel shows of a row: its defenses by column, the waiting ones worst first, its squares and the
  // prices of the ones still for sale.
  function rowFacts(row) {
    var found = looked();

    if (found.rowFacts[row]) return found.rowFacts[row];

    var list = (found.rows[row] || []).slice().sort(function (a, b) { return a.col - b.col; });
    var inRow = squares().filter(function (square) { return square.r === row; });
    var prices = inRow.filter(function (square) { return !square.own && square.price > 0; }).map(function (square) { return square.price; });
    var facts = {
      list: list,
      waiting: worstFirst(list.filter(needsRepair)),
      squares: inRow.length,
      mine: inRow.filter(function (square) { return square.own; }).length,
      prices: distinct(prices)
    };

    found.rowFacts[row] = facts;

    return facts;
  }

  // The defenses that have a setting (POWER or TARGET) by type, each type in the order its first defense comes.
  function typesWith(setting) {
    var found = looked();

    if (found.types[setting.field]) return found.types[setting.field];

    var types = [];
    var byType = {};

    defenses().forEach(function (defense) {
      if (!defense[setting.field]) return;

      if (!byType[defense.type]) {
        byType[defense.type] = [];
        types.push(byType[defense.type]);
      }

      byType[defense.type].push(defense);
    });

    found.types[setting.field] = types;

    return types;
  }

  function choiceWord(setting, name) {
    return setting.words[name] ? say(setting.words[name]) : name;
  }

  // ===== Drawing =====

  // Every part of the panel from the last redraw, by key: squares by place, list rows by defense id, the rest by name.
  // A part drawn from the same things as last time is put back as it is instead of being drawn again, so a refresh
  // where little changed writes little to the page. A defense row the plugin sent unchanged is the same object as
  // before (see withHeldRows), so a part drawn from it is kept by that object. New words draw everything again.
  var drawn = {};
  var drawing = {};
  var drawnWords = null;

  function reused(key, owner, marks, make) {
    var kept = drawn[key];

    // The same key twice in one redraw (two rows with one id) gets a node of its own: one node cannot stand in two places.
    if (drawing[key]) return make();

    if (kept && kept.owner === owner && kept.marks === marks) {
      drawing[key] = kept;

      return kept.node;
    }

    var node = make();

    drawing[key] = { owner: owner, marks: marks, node: node };

    return node;
  }

  // A part drawn from no defense row of its own. Its marks are everything it shows, so it is kept while they are the same.
  function part(key, marks, make) {
    return reused(key, null, marks, make);
  }

  // A part that holds other parts. It is kept while its own look is the same, and what it holds is put in again each redraw,
  // in its __dmInner when it keeps something else beside them.
  function holder(key, marks, make, content) {
    var node = part(key, marks, make);

    fill(node.__dmInner || node, content);

    return node;
  }

  // Puts these nodes in the parent in this order. A node already in its place is left alone, and a new one takes the
  // place of the old one it replaces, so the nodes around it do not move. The content is nodes, nulls to skip, and
  // lists of those.
  var fillPass = 0;

  function fill(parent, content) {
    var nodes = flat(content, []);
    var pass = ++fillPass;
    var i = 0;

    nodes.forEach(function (node) { node.__dmPass = pass; });

    while (i < nodes.length) {
      var here = parent.children[i];
      var node = nodes[i];
      var isLeaving = !!here && here.__dmPass !== pass;

      if (here === node) {
        i++;
      } else if (isLeaving && node.parentNode !== parent) {
        parent.replaceChild(node, here);
        i++;
      } else if (isLeaving) {
        parent.removeChild(here);
      } else {
        parent.insertBefore(node, here || null);
        i++;
      }
    }

    while (parent.children.length > nodes.length) parent.removeChild(parent.children[nodes.length]);
  }

  function flat(content, into) {
    content.forEach(function (item) {
      if (Array.isArray(item)) flat(item, into);
      else if (item) into.push(item);
    });

    return into;
  }

  // The lists that scroll, by class, as drawn last time and this time. A list kept in place keeps its scroll by itself;
  // one drawn new takes the scroll of the one before it.
  var shown = {};
  var showing = {};

  function scrolled(name, node) {
    showing[name] = node;

    return node;
  }

  function render() {
    var words = window.__sldefenseWords || ENGLISH;

    if (words !== drawnWords) {
      drawnWords = words;
      drawn = {};
    }

    var tops = scrollTops();

    drawing = {};
    showing = {};

    if (!TABS[state.tab]) state.tab = 'yard';
    if (state.sel != null && !byId(state.sel)) state.sel = null;
    if (state.moving != null && (!isActionsOn() || state.moving !== state.sel)) state.moving = null;
    if (state.upgrading != null && state.upgrading !== state.sel) state.upgrading = null;
    if (state.asking != null && (!isActionsOn() || state.asking !== state.cell)) state.asking = null;

    renderHead();
    renderTabs();

    if (state.tab === 'power') fill(ui.body, [typesTab(POWER)]);
    else if (state.tab === 'targets') fill(ui.body, [typesTab(TARGET)]);
    else if (state.tab === 'settings') fill(ui.body, [settingsTab()]);
    else fill(ui.body, [state.tab === 'list' ? listTab() : yard(), sidePanel()]);

    keepScrolls(tops);

    // Another pick starts at the top of the column, not where the last one was scrolled to.
    if (state.isTopWanted && showing['dm-insp']) showing['dm-insp'].scrollTop = 0;

    state.isTopWanted = false;
    drawn = drawing;
    shown = showing;
    renderKeys();
  }

  function scrollTops() {
    var tops = {};

    SCROLLERS.forEach(function (name) {
      if (shown[name]) tops[name] = shown[name].scrollTop || 0;
    });

    return tops;
  }

  function keepScrolls(tops) {
    SCROLLERS.forEach(function (name) {
      var node = showing[name];

      if (node && node !== shown[name] && tops[name]) node.scrollTop = tops[name];
    });
  }

  // The head is drawn again only when something it shows changed: the counts, the points or the words. A click that
  // picks a square or a row, or a refresh that changed none of those, leaves it as it is. The tabs go the same way.
  var drawnHead = null;
  var drawnTabs = null;

  function renderHead() {
    var found = looked();
    var all = defenses();
    var placed = state.data.yard ? say('placed', all.length, found.ownedCount, squares().length) : say('placedOnly', all.length);
    var points = state.data.points;
    var shows = JSON.stringify([placed, found.damaged, found.broken, found.on, found.powered, found.low.length, points]);
    var kept = drawnHead;

    if (kept && kept.head === ui.head && kept.words === drawnWords && kept.shows === shows) return;

    var figures = el('div', 'ex-figs dm-figs');

    if (all.length > 0) {
      add(figures, figure('damaged', found.damaged, found.damaged > 0 ? 'ex-warn' : ''), figure('broken', found.broken, found.broken > 0 ? 'ex-bad' : ''));

      if (found.supplied > 0) figures.appendChild(figure('lowAmmo', found.low.length, found.low.length > 0 ? 'ex-warn' : ''));
      if (found.powered > 0) figures.appendChild(figure('poweredOn', found.on + ' / ' + found.powered, ''));
    }

    if (points != null) figures.appendChild(figure('points', number(points), ''));

    ui.head.textContent = '';
    add(ui.head, add(el('div', 'ex-logo dm-logo'), svg(SHIELD_PATH)), add(el('div', 'dm-ttl'), el('div', 'ex-title', say('title')), el('div', 'ex-sub', placed)),
      el('div', 'ex-gap'), figures, act(el('button', 'ex-x', '\u00d7'), 'close'));
    drawnHead = { head: ui.head, words: drawnWords, shows: shows };
  }

  function figure(key, value, tone) {
    return add(el('span', 'ex-fig'), el('span', '', say(key)), el('b', tone, String(value)));
  }

  function number(value) {
    return window.ExiledText && window.ExiledText.number ? window.ExiledText.number(value) : String(value);
  }

  function renderTabs() {
    var waiting = looked().needing.length;
    var shows = state.tab + '|' + waiting + '|' + defenses().length;
    var kept = drawnTabs;

    if (kept && kept.tabs === ui.tabs && kept.words === drawnWords && kept.shows === shows) return;

    ui.tabs.textContent = '';

    [['yard', 'tabYard'], ['list', 'tabList'], ['power', 'tabPower'], ['targets', 'tabTargets'], ['settings', 'tabSettings']].forEach(function (tab) {
      var node = act(el('button', 'ex-tab' + (state.tab === tab[0] ? ' on' : ''), say(tab[1])), 'tab', tab[0]);

      if (tab[0] === 'yard' && waiting > 0) node.appendChild(el('b', 'bad', String(waiting)));
      if (tab[0] === 'list' && defenses().length > 0) node.appendChild(el('b', '', String(defenses().length)));

      ui.tabs.appendChild(node);
    });

    drawnTabs = { tabs: ui.tabs, words: drawnWords, shows: shows };
  }

  // ===== The yard =====

  function yard() {
    var data = state.data;
    var mover = state.moving != null ? byId(state.moving) : null;
    var content = [];

    if (defenses().length === 0 && !data.yard) {
      content.push(emptyNote());
    } else {
      content.push(part('_top', mover ? 'move|' + mover.name : 'hint', function () { return yardTop(mover); }));

      if (data.yard) content.push(wall(data.yard), grid(data.yard), part('_road', '', function () { return el('div', 'dm-road ex-soft', say('road')); }));

      content.push(offGrid());

      if (data.yard) content.push(legend());
    }

    return scrolled('dm-yard', holder('_yard', '', function () { return el('div', 'ex-scroll dm-yard'); }, content));
  }

  function emptyNote() {
    var text = state.data.note || say('empty');

    return part('_note', text, function () { return el('div', 'ex-note', text); });
  }

  function yardTop(mover) {
    return add(el('div', 'dm-ytop'), el('b', '', say('house')), el('span', 'dm-hint ex-soft' + (mover ? ' dm-moving' : ''), mover ? say('moveHint', mover.name) : say('hint')));
  }

  function columns(yard) {
    return '34px repeat(' + yard.cols + ',minmax(0,1fr))';
  }

  // A door or window is three squares wide, the width of the sandbags that block it, centred on where it stands.
  function wall(yard) {
    var features = yard.wall || [];

    return part('_wall', yard.cols + '|' + JSON.stringify(features), function () {
      var box = el('div', 'dm-wall');

      box.style.gridTemplateColumns = columns(yard);
      box.appendChild(el('div'));

      features.forEach(function (feature) {
        var first = Math.max(1, Math.min(yard.cols - 2, Math.round(feature.at) - 1));
        var node = el('div', 'dm-wf dm-' + feature.kind, say(feature.kind));

        node.style.gridColumn = (first + 1) + ' / ' + (first + 4);
        box.appendChild(node);
      });

      return box;
    });
  }

  function grid(yard) {
    var nodes = [];

    for (var row = 1; row <= yard.rows; row++) {
      nodes.push(rowLabel(row));

      for (var col = 1; col <= yard.cols; col++) nodes.push(cell(row, col));
    }

    return holder('_grid', String(yard.cols), function () {
      var box = el('div', 'dm-grid');

      box.style.gridTemplateColumns = columns(yard);

      return box;
    }, nodes);
  }

  function rowLabel(row) {
    var isOn = state.row === row;
    var hasSquare = !!looked().owned[row];
    var waiting = looked().waiting[row] || 0;

    return part('l' + row, isOn + '|' + hasSquare + '|' + waiting, function () {
      var node = act(el('div', 'dm-rlab' + (isOn ? ' dm-on' : '') + (hasSquare ? '' : ' dm-none'), String(row)), 'row', row);

      if (waiting > 0) node.appendChild(el('i', '', String(waiting)));

      return node;
    });
  }

  function cell(row, col) {
    var key = row + ':' + col;
    var square = squareAt(row, col);
    var defense = defenseAt(row, col);
    var own = !!(square && square.own);
    var plan = planAt(row, col);
    var marks = (state.row === row ? ' dm-inrow' : '') + (state.cell === key ? ' dm-sel' : '') + (plan ? ' dm-plan' : '') + (state.moving != null && own ? ' dm-target' : '');

    // A yard that turns a corner leaves places in the grid with no square, where the house stands.
    if (!square && !defense && !plan) return reused('c' + key, null, 'gap', function () { return el('div', 'dm-cell dm-gap'); });

    if (defense) return reused('c' + key, defense, marks + (state.sel === defense.id ? '|sel' : ''), function () { return defenseCell(defense, marks); });

    var price = square ? square.price : 0;
    var planned = plan ? '|' + plan.kind + plan.id + '|' + plan.icon + '|' + plan.name : '';

    if (!own && buyMark(square) === 'can') marks += ' dm-can';

    return reused('c' + key, null, marks + '|' + own + '|' + price + planned, function () { return emptyCell(key, own, price, marks, plan); });
  }

  // A planned install or move headed for an empty square shows there faded, the way Layout shows a plan.
  function emptyCell(key, own, price, marks, plan) {
    var inner = el('div', 'dm-in');

    if (plan) inner.appendChild(icon(plan, 'dm-ci dm-ghost'));

    if (!own) {
      if (price > 0 && !plan) inner.appendChild(el('span', 'dm-price', String(price)));

      return add(act(el('div', 'dm-cell dm-buy' + marks), 'cell', key), inner);
    }

    return add(act(el('div', 'dm-cell dm-empty' + marks), 'cell', key), inner);
  }

  function mark(path, className) {
    return add(el('i', 'dm-mk ' + className), svg(path));
  }

  function defenseCell(defense, marks) {
    var classes = 'dm-cell dm-def dm-s-' + defense.state + marks + (state.sel === defense.id ? ' dm-sel' : '') + (defense.queued ? ' dm-q' : '') + (defense.power && defense.power.on ? ' dm-on' : '');
    var inner = el('div', 'dm-in');

    inner.appendChild(icon(defense, 'dm-ci'));
    if (defense.power) inner.appendChild(mark(BOLT_PATH, 'dm-pw'));
    if (defense.queued || isReloading(defense)) inner.appendChild(mark(WRENCH_PATH, 'dm-qd'));
    if (isLow(defense)) inner.appendChild(mark(AMMO_PATH, 'dm-am'));
    if (defense.state !== 'intact') inner.appendChild(track(defense));

    return add(act(el('div', classes), 'pick', defense.id), inner);
  }

  // Defenses the grid has no square for (or every defense when there is no grid), so each can still be picked.
  function offGrid() {
    var list = looked().offGrid;

    if (list.length === 0) return null;

    var cells = list.map(function (defense) {
      return reused('o' + defense.id, defense, state.sel === defense.id ? 'sel' : '', function () { return defenseCell(defense, ''); });
    });
    var label = part('_olab', '', function () { return el('span', 'ex-soft', say('offGridLabel')); });

    return holder('_other', '', function () { return el('div', 'dm-other'); }, [label, cells]);
  }

  function legend() {
    var isPlanShown = isActionsOn();
    var hasAmmo = looked().supplied > 0;

    return part('_legend', isPlanShown + '|' + hasAmmo, function () {
      var box = el('div', 'dm-legend ex-soft');
      var entries = [['damaged', 'damaged'], ['broken', 'broken'], ['queued', 'queuedChip'], ['empty', 'legEmpty'], ['buy', 'legBuy']];

      if (isPlanShown) entries.push(['plan', 'legPlan']);

      entries.forEach(function (entry) {
        box.appendChild(add(el('span'), el('i', 'dm-lg dm-' + entry[0]), el('span', '', say(entry[1]))));
      });

      if (hasAmmo) box.appendChild(add(el('span'), add(el('i', 'dm-low'), svg(AMMO_PATH)), el('span', '', say('lowAmmo'))));

      return box;
    });
  }

  // ===== Every defense =====

  // What each chip above the list leaves in it.
  var FILTERS = {
    all: function () { return true; },
    needsRepair: needsRepair,
    broken: function (defense) { return defense.state === 'broken'; },
    lowAmmo: isLow,
    queuedChip: function (defense) { return !!defense.queued || isReloading(defense); },
    powered: function (defense) { return !!defense.power; },
    canUpgradeChip: function (defense) { return !!defense.canUpgrade; }
  };

  function listTab() {
    if (defenses().length === 0) return [holder('_ltab', 'empty', function () { return el('div', 'ex-main'); }, [emptyNote()])];

    var groups = grouped();
    var nodes = [];
    var left = state.limit;

    for (var i = 0; i < groups.length && left > 0; i++) {
      var group = groups[i];

      nodes.push(groupHead(group), groupCards(group, left));
      left -= group.list.length;
    }

    if (groups.length === 0) nodes.push(part('_nomatch', '', function () { return el('div', 'ex-note', say('noMatch')); }));

    var scroller = scrolled('dm-dlist', holder('_dlist', '', listScroller, nodes));

    return [holder('_ltab', 'list', function () { return el('div', 'ex-main'); }, [filters(), scroller])];
  }

  // The list's own scroller, which asks for more cards when its end comes near.
  var growing = null;

  function listScroller() {
    var box = el('div', 'ex-scroll dm-dlist');

    box.__dmInner = el('div', 'dm-group');
    box.appendChild(box.__dmInner);

    if (growing) growing.stop();

    growing = look().grow(box, function () {
      if (state.tab !== 'list' || state.limit >= shownCount()) return;

      state.limit += LIST_STEP;
      render();
      growing.again();
    });

    return box;
  }

  // The defenses the chip and the search leave, by type, each type in the order its first defense comes.
  function grouped() {
    var found = looked();
    var by = state.filter + '|' + state.query;

    if (found.groups && found.groupsBy === by) return found.groups;

    var keep = FILTERS[state.filter] || FILTERS.all;
    var wanted = state.query.trim().toLowerCase();
    var groups = [];
    var byType = Object.create(null);

    found.shownCount = 0;

    defenses().forEach(function (defense) {
      if (!keep(defense) || (wanted && String(defense.name).toLowerCase().indexOf(wanted) < 0)) return;

      if (!byType[defense.type]) {
        byType[defense.type] = { type: defense.type, list: [] };
        groups.push(byType[defense.type]);
      }

      byType[defense.type].list.push(defense);
      found.shownCount++;
    });

    found.groups = groups;
    found.groupsBy = by;

    return groups;
  }

  function shownCount() {
    grouped();

    return looked().shownCount;
  }

  function filters() {
    var all = defenses();
    var chips = Object.keys(FILTERS).map(function (name) { return [name, all.filter(FILTERS[name]).length]; });
    var find = part('_find', '', function () {
      var input = el('input');

      input.setAttribute('placeholder', say('search'));
      input.setAttribute('data-find', '1');
      input.value = state.query;

      return add(el('div', 'ex-find'), input);
    });
    var row = part('_chips', state.filter + JSON.stringify(chips), function () {
      var box = el('div', 'ex-chips');

      chips.forEach(function (chip) {
        // A chip with nothing behind it stays away, unless it is the one picked.
        if (chip[1] === 0 && chip[0] !== 'all' && chip[0] !== state.filter) return;

        var tone = chip[0] === 'needsRepair' || chip[0] === 'broken' || chip[0] === 'lowAmmo' ? ' warn' : '';

        box.appendChild(add(act(el('button', 'ex-chip' + tone + (state.filter === chip[0] ? ' on' : ''), say(chip[0])), 'filter', chip[0]), el('b', '', String(chip[1]))));
      });

      return box;
    });

    return holder('_filters', '', function () { return el('div', 'dm-filters'); }, [find, row]);
  }

  function groupHead(group) {
    var first = group.list[0];
    var kind = kindOf(group.type);

    return part('g' + group.type, JSON.stringify([first.name, first.icon, group.list.length, kind ? kind.tier : 0]), function () {
      return add(el('div', 'ex-h'), icon(first, 'dm-i18'), el('span', '', first.name), el('em', '', String(group.list.length)), kind && kind.tier > 0 ? el('em', '', say('level', kind.tier)) : null);
    });
  }

  function groupCards(group, limit) {
    var cards = group.list.slice(0, limit).map(function (defense) {
      var marks = (state.data.yard ? 'grid' : 'nogrid') + (state.sel === defense.id ? '|on' : '');

      return reused('d' + defense.id, defense, marks, function () { return drawCard(defense); });
    });

    return holder('gc' + group.type, '', function () { return el('div', 'dm-cards'); }, cards);
  }

  function drawCard(defense) {
    var node = act(el('div', 'ex-card act dm-card' + (state.sel === defense.id ? ' on' : '')), 'pick', defense.id);
    var foot = el('div', 'dm-cfoot');
    var power = defense.power;

    // The name is in the heading above the cards, so a card opens with where it stands.
    add(node, add(el('div', 'dm-ctop'), icon(defense, 'dm-i30'), add(el('div', 'dm-nm'), el('b', '', where(defense)), power ? el('small', power.on ? 'ex-good' : '', say(power.on ? 'onNow' : 'offNow')) : null), statePill(defense)));
    add(node, add(el('div', 'dm-supply'), svg(SHIELD_PATH), track(defense), el('span', '', defense.cur + ' / ' + defense.max)));

    if (defense.supply) node.appendChild(add(el('div', 'dm-supply'), icon(defense.supply, 'dm-i18'), supplyBar(defense.supply), el('span', defense.supply.low ? 'dm-low' : '', defense.supply.left + ' / ' + defense.supply.max)));

    if (needsReload(defense)) foot.appendChild(button(say('reload'), 'reload', defense.id, defense.supply.can));
    if (needsRepair(defense)) foot.appendChild(button(say('repair'), 'repair', defense.id, defense.canRepair));

    return add(node, foot.firstChild ? foot : null);
  }

  // ===== The column on the right =====

  function sidePanel() {
    var picked = state.sel != null ? byId(state.sel) : null;
    var content;

    if (picked) content = inspector(picked);
    else if (state.row != null && state.data.yard) content = rowPanel(state.row);
    // A square that has since been built on (an install finished) goes back to the list of work.
    else if (state.cell != null && state.data.yard && !isBuiltOn(state.cell)) content = squarePanel(state.cell);
    else content = workPanel();

    return holder('_side', '', function () { return el('div', 'ex-det dm-side'); }, [lockBanner(), content]);
  }

  function isBuiltOn(key) {
    return key in looked().worst;
  }

  function lockBanner() {
    var locked = state.data.locked;

    if (!locked) return null;

    return part('_lock', String(locked), function () { return el('div', 'dm-lock', locked); });
  }

  function back() {
    return act(el('button', 'ex-btn dm-back', '\u2039 ' + say('back')), 'back');
  }

  // The scrolling list of rows the repair list, the row panel and the square panel all use.
  function listBox(rows) {
    return scrolled('dm-rlist', holder('_rlist', '', function () { return el('div', 'ex-scroll dm-rlist'); }, rows));
  }

  // Items with how many a job takes, or how many are free of how many it would take. The ones that fall short are red.
  function costChips(cost) {
    if (!cost || cost.length === 0) return null;

    return chipsOf(cost, function (entry) { return String(entry.count); }, function (entry) { return entry.short > 0; });
  }

  function haveChips(items) {
    return chipsOf(items, function (item) { return item.free + ' / ' + item.need; }, function (item) { return item.free < item.need; });
  }

  function chipsOf(items, amount, isShort) {
    var box = el('div', 'dm-chips');

    items.forEach(function (item) {
      box.appendChild(add(el('span', 'dm-chip' + (isShort(item) ? ' dm-short' : '')), icon(item, 'dm-i18'), el('b', '', amount(item)), el('span', '', item.name)));
    });

    return box;
  }

  function statePill(defense) {
    if (defense.queued) return el('span', 'ex-pill', say(QUEUED_WORD[defense.queued] || defense.queued));
    if (isReloading(defense)) return el('span', 'ex-pill', say('reloadQueued'));

    return el('span', 'ex-pill ' + STATE_TONE[defense.state], say(STATE_WORD[defense.state] || defense.state));
  }

  // One defense in a list. Where it stands reads differently with and without a grid, so that is part of what it was
  // drawn from.
  function repairRow(defense) {
    return reused('r' + defense.id, defense, state.data.yard ? 'grid' : 'nogrid', function () { return drawRepairRow(defense); });
  }

  function drawRepairRow(defense) {
    var node = act(el('div', 'ex-row act dm-rrow'), 'pick', defense.id);
    var name = el('div', 'dm-nm');

    add(name, el('b', '', defense.name), el('small', '', where(defense)), track(defense));

    if (needsRepair(defense)) add(name, costChips(defense.cost));
    if (!defense.canRepair && !defense.queued && defense.why) name.appendChild(el('span', 'dm-why', defense.why));

    add(node, icon(defense, 'dm-i30'), name);

    return add(node, needsRepair(defense) ? button(say('repair'), 'repair', defense.id, defense.canRepair) : statePill(defense));
  }

  // With nothing picked the column says what needs doing: repairs, ammo and fuel, and what is planned.
  function workPanel() {
    var data = state.data;
    var list = looked().needing;
    var queued = looked().queued;
    var isOff = isLocked();
    var foot = part('_rfoot', queued + '|' + data.clearAll + '|' + isOff, function () {
      return add(el('div', 'dm-sfoot'), queued > 0 ? el('span', 'ex-soft', say('queuedCount', queued)) : null, el('span', 'ex-gap'), button(say('clearAll', data.clearAll), 'clearbroken', null, !isOff && data.clearAll > 0, 'danger'));
    });

    if (list.length === 0) {
      var calm = part('_calm', String(queued), function () {
        return add(el('div', 'dm-calm'), svg(SHIELD_PATH), add(el('div'), el('b', '', say('allGood')), el('span', 'ex-soft', queued > 0 ? say('queuedCount', queued) : say('nothingNeeds'))));
      });

      return [calm, supplyPart(), plannedList(), part('_space', '', function () { return el('div', 'ex-gap'); }), foot];
    }

    var materials = data.materials || [];
    var short = materials.filter(function (material) { return material.free < material.need; });
    var warning = short.length > 0 ? say('shortOf', short.map(function (material) { return material.name + ' ' + material.free + ' / ' + material.need; }).join(say('listComma'))) : ''; // text-rules: a name then numbers, like "Plank 3 / 5"
    var top = part('_big', JSON.stringify([list.length, data.repairAll, isOff, materials]), function () {
      return add(el('div', 'dm-box'), heading(say('needsRepair'), list.length), materials.length > 0 ? haveChips(materials) : null,
        iconButton(WRENCH_PATH, say('repairAll', data.repairAll), 'repairall', null, !isOff && data.repairAll > 0, 'ex-go dm-wide'),
        warning ? el('div', 'dm-why', warning) : null);
    });

    return [top, listBox(list.map(repairRow)), supplyPart(), plannedList(), foot];
  }

  function heading(text, count) {
    return add(el('div', 'ex-h'), el('span', '', text), count != null ? el('em', '', String(count)) : null);
  }

  // The ammo and fuel the defenses here take, and one press that fills them all.
  function supplyPart() {
    var supplies = state.data.supplies || [];
    var count = state.data.reloadAll || 0;

    if (supplies.length === 0) return null;

    return part('_supplies', JSON.stringify([supplies, count, looked().low.length]), function () {
      return add(el('div', 'dm-box'), heading(say('ammo'), null), haveChips(supplies),
        looked().low.length > 0 ? el('div', 'dm-why', say('lowCount', looked().low.length)) : null,
        iconButton(AMMO_PATH, say('reloadAll', count), 'reloadall', null, count > 0, 'ex-btn dm-wide'));
    });
  }

  // The inspector is drawn again only when its defense row or something else it shows changed.
  function inspector(defense) {
    var canMove = isActionsOn() && isOnGrid(defense);
    var isMovePlanned = canMove && hasMovePlanned(defense);
    var kind = kindOf(defense.type);
    var marks = [isOnGrid(defense), canMove, isMovePlanned, state.moving === defense.id, state.upgrading === defense.id, isLocked(), JSON.stringify(kind)].join('|');
    var content = reused('_insp', defense, marks, function () { return drawInspector(defense, kind, canMove, isMovePlanned); });
    var top = part('_iback', '', back);

    return [top, scrolled('dm-insp', holder('_ibox', '', function () { return el('div', 'ex-scroll dm-stack'); }, [content]))];
  }

  function drawInspector(defense, kind, canMove, isMovePlanned) {
    var info = add(el('div'), el('div', 'ex-name', defense.name), el('div', 'ex-soft', where(defense)));
    var acts = el('div', 'dm-acts');
    var condition = el('div', 'dm-tall');
    var nodes = [add(el('div', 'dm-ihd'), icon(defense, 'dm-i72'), info), condition];

    info.appendChild(el('span', 'ex-pill ' + STATE_TONE[defense.state], say(STATE_WORD[defense.state] || defense.state)));

    if (defense.queued) info.appendChild(el('span', 'ex-pill', say(QUEUED_WORD[defense.queued] || defense.queued)));

    add(condition, add(el('div', 'dm-hpl'), el('span', '', say('condition')), el('b', '', defense.cur + ' / ' + defense.max)), track(defense));

    if (needsRepair(defense)) nodes.push(costChips(defense.cost));

    if (defense.queued) acts.appendChild(button(say(QUEUED_WORD[defense.queued] || defense.queued), 'repair', defense.id, false));
    else if (defense.state === 'intact') acts.appendChild(button(say('nothingToRepair'), 'repair', defense.id, false));
    else acts.appendChild(iconButton(WRENCH_PATH, say('repair'), 'repair', defense.id, defense.canRepair, 'ex-go'));

    if (canMove) acts.appendChild(moveButton(defense, isMovePlanned));

    acts.appendChild(button(say('remove'), 'remove', defense.id, defense.canRemove, 'danger'));
    nodes.push(acts);

    if (needsRepair(defense) && !defense.canRepair) nodes.push(why(defense.why));
    if (isMovePlanned) nodes.push(why(say('movePlanned')));
    if (!defense.canRemove) nodes.push(why(defense.removeWhy));

    nodes.push(supplyBox(defense), upgradeBox(defense, kind), statsBox(kind));

    if (defense.power) nodes.push(power(defense));
    if (defense.target) nodes.push(target(defense));

    return nodes;
  }

  function why(text) {
    return text ? el('div', 'dm-why', text) : null;
  }

  function supplyBox(defense) {
    var supply = defense.supply;

    if (!supply) return null;

    return add(el('div', 'dm-box dm-tall'),
      add(el('div'), add(el('div', 'dm-hpl'), icon(supply, 'dm-i18'), el('span', '', supply.name), el('b', supply.low ? 'ex-warn' : '', supply.left + ' / ' + supply.max)), supplyBar(supply)),
      iconButton(AMMO_PATH, say(supply.queued ? 'reloadQueued' : supply.full ? 'full' : 'reload'), 'reload', defense.id, supply.can, 'ex-btn dm-wide'),
      supply.can || supply.full || supply.queued ? null : why(supply.why));
  }

  // The next level with everything the upgrade takes. Upgrade asks once before it spends, as Buy does.
  function upgradeBox(defense, kind) {
    var next = kind && kind.next;

    if (!next) return null;

    var box = add(el('div', 'dm-box'), add(el('div', 'dm-ctop'), icon(next, 'dm-i30'), add(el('div', 'dm-nm'), el('small', '', say('upgradesTo')), el('b', '', next.name))), costChips(defense.up));

    if (state.upgrading === defense.id && defense.canUpgrade) {
      return add(box, el('p', 'dm-desc', say('upgradeAsk')), add(el('div', 'dm-acts'), button(say('upgrade'), 'upgrade', defense.id, true, 'on'), button(say('cancel'), 'noupgrade', null, true)));
    }

    return add(box, iconButton(UP_PATH, say('upgrade'), 'askupgrade', defense.id, defense.canUpgrade, 'ex-btn dm-wide'), defense.canUpgrade || defense.queued ? null : why(defense.upgradeWhy));
  }

  // What the type does, and next to it what the next level would do.
  function statsBox(kind) {
    if (!kind || !kind.stats || kind.stats.length === 0) return null;

    var box = el('div', 'dm-stats');
    var now = valuesOf(kind.stats);
    var then = kind.next ? valuesOf(kind.next.stats) : {};
    var keys = Object.keys(now).concat(Object.keys(then).filter(function (key) { return !(key in now); }));

    keys.forEach(function (key) {
      var value = el('b', '', key in now ? statText(key, now[key]) : '0');

      if (key in then && then[key] !== now[key]) {
        value.textContent += ' \u2192 ';
        value.appendChild(el('span', 'ex-good', statText(key, then[key])));
      }

      add(box, el('span', '', say('stat_' + key)), value);
    });

    return add(el('div', 'dm-box'), add(heading(say('stats'), null), kind.tier > 0 ? el('em', '', say('level', kind.tier)) : null), box);
  }

  function valuesOf(stats) {
    var values = {};

    (stats || []).forEach(function (stat) { values[stat.key] = stat.value; });

    return values;
  }

  function statText(key, value) {
    var shown = number(stepped(value));

    if (PERCENTS[key]) return shown + '%';
    if (SECONDS[key]) return say('seconds', shown);
    if (METERS[key]) return say('meters', shown);

    return shown;
  }

  // Move starts picking a square for the defense, and while picking it lets the move go. A wave lock is said in the
  // banner at the top; a move already planned is said under the buttons.
  function moveButton(defense, isMovePlanned) {
    if (state.moving === defense.id) return button(say('stopMoving'), 'stopmove', null, true, 'on');

    return button(say('move'), 'startmove', defense.id, !isLocked() && !isMovePlanned);
  }

  // The installs and moves waiting in the game's plan queue, each with a Cancel. Cancelling only stops work, so it is
  // never greyed by a wave.
  function plannedList() {
    var list = plans();

    if (list.length === 0) return null;

    var rows = list.map(function (plan) {
      return part('p' + plan.kind + '|' + plan.id, JSON.stringify(plan), function () { return planRow(plan); });
    });
    var top = part('_psect', String(list.length), function () { return heading(say('planned'), list.length); });
    var box = scrolled('dm-plist', holder('_plist', '', function () { return el('div', 'dm-plist'); }, rows));

    return holder('_plans', '', function () { return el('div', 'dm-plans'); }, [top, box]);
  }

  function planRow(plan) {
    var isOnGridPlan = plan.r != null && plan.c != null;
    var what = isOnGridPlan ? say(plan.kind === 'move' ? 'planMove' : 'planInstall', plan.name, plan.r, plan.c) : plan.name;

    return add(el('div', 'ex-row'), icon(plan, 'dm-i30'), add(el('div', 'dm-nm'), el('b', '', what)), button(say('cancel'), 'cancel', plan.kind + '|' + plan.id, true));
  }

  // A powered defense's own setting: follow its type, or one of the modes. The pick shows what is set now.
  function power(defense) {
    var p = defense.power;

    return add(el('div', 'dm-box'), add(heading(say('tabPower'), null), el('span', 'ex-gap'), el('span', p.on ? 'ex-pill good' : 'ex-pill', say(p.on ? 'onNow' : 'offNow'))),
      p.managed ? null : why(say('unmanaged')), ownOptions(defense, POWER));
  }

  // Who the defense attacks first, set the same way.
  function target(defense) {
    return add(el('div', 'dm-box'), heading(say('tabTargets'), null), ownOptions(defense, TARGET));
  }

  function ownOptions(defense, setting) {
    var held = defense[setting.field];
    var list = el('div', 'dm-opts');

    list.appendChild(option(say('sameAsType', defense.name, held.typeMode ? held.typeMode.label : ''), setting.field, defense.id + '|' + NO_MODE, held.own == null));

    setting.names.forEach(function (name) { list.appendChild(option(choiceWord(setting, name), setting.field, defense.id + '|' + name, held.own === name)); });

    return list;
  }

  function option(text, action, args, isOn) {
    return act(el('button', 'ex-btn' + (isOn ? ' on' : ''), text), action, args);
  }

  function rowPanel(row) {
    var isStraight = !!state.data.yard.straight;
    var facts = rowFacts(row);
    var marks = [row, isStraight, facts.list.length, facts.mine, facts.squares, facts.prices, facts.waiting.length, isLocked()].join('|');
    var top = part('_row', marks, function () { return drawRowTop(row, isStraight, facts); });
    var shownRows = facts.waiting.length > 0 ? facts.waiting : facts.list;

    return [top, listBox(shownRows.map(function (defense) { return repairRow(defense); }))];
  }

  function drawRowTop(row, isStraight, facts) {
    var info = add(el('div'), el('div', 'ex-name', say('row', row)));
    var desc = say('rowInfo', facts.list.length, facts.mine, facts.squares);

    // In a yard that turns a corner a row's number does not say how far it is from the house.
    if (isStraight) info.appendChild(el('div', 'ex-soft', row === 1 ? say('againstHouse') : say('rowsOut', row - 1)));

    // A single price gets its count line, so a price of 1 reads "1 Survival Point".
    if (facts.prices.length === 1) desc += ' ' + say('rowPrice', facts.prices[0]);
    else if (facts.prices.length > 1) desc += ' ' + say('rowPrices', facts.prices.join(' / '));

    var nodes = [back(), add(el('div', 'dm-ihd'), el('div', 'dm-rbig', String(row)), info), el('p', 'dm-desc', desc)];

    if (facts.waiting.length > 0) nodes.push(iconButton(WRENCH_PATH, say('repairRow', row, facts.waiting.length), 'repairrow', row, !isLocked(), 'ex-go'));

    return nodes;
  }

  function distinct(values) {
    return values.filter(function (value, i) { return values.indexOf(value) === i; }).sort(function (a, b) { return a - b; });
  }

  function squarePanel(key) {
    var at = key.split(':').map(Number);
    var square = squareAt(at[0], at[1]);
    var isMine = !!(square && square.own);
    var packages = isMine ? state.data.packages || [] : [];
    var marks = JSON.stringify([key, isMine, square ? square.n : null, square ? square.price : null, isActionsOn(), buyMark(square), state.asking === state.cell, state.data.points, isLocked(), packages.length]);
    var top = part('_square', marks, function () { return drawSquareTop(at, square, isMine, packages); });

    if (packages.length === 0) return top;

    var rows = packages.map(function (pack) {
      return part('k' + pack.type, JSON.stringify([pack, square.n, isLocked()]), function () { return installRow(square, pack); });
    });

    return [top, listBox(rows)];
  }

  // What the plugin says about buying a square: null when it can be bought, else why not. No word at all means no.
  function buyMark(square) {
    var reason = square ? (state.data.buy || {})[square.n] : undefined;

    if (reason === null) return 'can';
    if (reason === undefined) return 'no';

    return 'why|' + reason;
  }

  function drawSquareTop(at, square, isMine, packages) {
    var badge = add(el('div', 'dm-rbig'), svg(isMine ? PLUS_PATH : LOCK_PATH));
    var info = add(el('div'), el('div', 'ex-name', say(isMine ? 'emptySquare' : 'notYours')), el('div', 'ex-soft', say('where', at[0], at[1])));
    var top = [back(), add(el('div', 'dm-ihd'), badge, info)];

    if (!isMine && square && isActionsOn()) return top.concat(buyPart(square));
    if (!isMine) return top.concat(el('p', 'dm-desc', square ? say('unlockFor', square.price) : say('unlockIt')));
    if (packages.length === 0) return top.concat(el('p', 'dm-desc', say('twoSentences', say('noPackages'), say('buildHere'))));

    return top.concat(el('p', 'dm-desc', say('installHere')));
  }

  // A square for sale: its price, the player's points and Buy, which asks once before it spends. A square that can't
  // be bought has Buy greyed and says why under it; the plugin sends the reason, null when it can be bought.
  function buyPart(square) {
    var reason = (state.data.buy || {})[square.n];
    var canBuy = reason === null;
    var acts = el('div', 'dm-acts');

    if (canBuy && state.asking === state.cell) {
      add(acts, button(say('buy'), 'buy', square.n, true, 'on'), button(say('cancel'), 'nobuy', null, true));

      return [el('p', 'dm-desc', say('buyAsk', square.price)), acts];
    }

    var points = state.data.points;
    var desc = say('costs', square.price) + (points != null ? ' ' + say('youHave', points) : '');

    acts.appendChild(button(say('buy'), 'askbuy', null, canBuy, 'on'));

    return [el('p', 'dm-desc', desc), acts, why(reason)];
  }

  // One packed defense the square could take: where its packages are, and its Install button.
  function installRow(square, pack) {
    var counts = [];

    if (pack.yard > 0) counts.push(say('inYard', pack.yard));
    if (pack.bank > 0) counts.push(say('inBank', pack.bank));

    return add(el('div', 'ex-row'), icon(pack, 'dm-i30'), add(el('div', 'dm-nm'), el('b', '', pack.name), el('small', '', counts.join(say('listComma')))),
      button(say('install'), 'install', square.n + '|' + pack.type, !isLocked()));
  }

  // ===== The Power and Targets tabs =====

  function typesTab(setting) {
    var types = typesWith(setting);
    var cards = types.length > 0 ? types.map(function (list) { return typeCard(list, setting); }) : part('_no' + setting.field, '', function () { return el('div', 'ex-note', say(setting.none)); });
    var box = scrolled('dm-pcards', holder('_cards' + setting.field, types.length > 0 ? 'cards' : '', function () { return el('div', types.length > 0 ? 'ex-scroll dm-pcards' : 'ex-scroll'); }, [cards]));
    var note = part('_note' + setting.field, '', function () { return el('div', 'ex-soft', say(setting.note)); });

    return holder('_tab' + setting.field, '', function () { return el('div', 'dm-ptab'); }, [note, box]);
  }

  // A type's card is drawn again only when the global default or something it shows of its defenses changed.
  function typeCard(list, setting) {
    var global = state.data[setting.global];
    var shows = list.map(function (defense) {
      var held = defense[setting.field];

      return [defense.id, defense.name, defense.icon, defense.row, defense.col, held.on, held.own, held.typeOwn];
    });
    var marks = JSON.stringify([global ? global.label : '', state.data.yard != null, shows]);

    return part('t' + setting.field + list[0].type, marks, function () { return drawTypeCard(list, setting); });
  }

  // Every defense of one type: the type's own setting, and the ones set on their own with a way back to the type's.
  function drawTypeCard(list, setting) {
    var first = list[0];
    var press = setting.field + 'type';
    var typeOwn = first[setting.field].typeOwn;
    var global = state.data[setting.global];
    var card = el('div', 'ex-card dm-ptype');
    var seg = el('div', 'dm-seg');
    var own = list.filter(function (defense) { return defense[setting.field].own != null; });
    var on = list.filter(function (defense) { return setting === POWER && defense.power.on; }).length;
    var pill = setting === POWER ? el('span', on > 0 ? 'ex-pill good' : 'ex-pill', say('onCount', on, list.length)) : null;

    seg.appendChild(option(say('global', global ? global.label : ''), press, first.id + '|' + NO_MODE, typeOwn == null));

    setting.names.forEach(function (name) { seg.appendChild(option(choiceWord(setting, name), press, first.id + '|' + name, typeOwn === name)); });

    add(card, add(el('div', 'dm-ihd'), icon(first, 'dm-i56'), add(el('div'), el('div', 'ex-name', first.name), el('div', 'ex-soft', say('placedOnly', list.length))), pill),
      el('div', 'ex-soft', say('everyType', first.name)), seg, heading(say('ownList'), own.length));

    if (own.length === 0) card.appendChild(el('p', 'dm-desc', say(setting.noneOwn)));

    own.forEach(function (defense) {
      card.appendChild(add(el('div', 'ex-row dm-orow'), el('span', 'ex-gap', where(defense)), el('b', '', choiceWord(setting, defense[setting.field].own)), button(say('followType'), setting.field, defense.id + '|' + NO_MODE, true)));
    });

    return card;
  }

  // ===== The Settings tab =====

  function settingsTab() {
    var s = state.data.settings;
    var content = s ? part('_set', JSON.stringify(s), function () { return settingsGrid(s); }) : part('_noset', '', function () { return el('div', 'ex-note', say('noSettings')); });

    return scrolled('dm-stab', holder('_stab', '', function () { return el('div', 'ex-scroll dm-stab'); }, [content]));
  }

  function settingsGrid(s) {
    var left = el('div', 'dm-col');
    var right = el('div', 'dm-col');
    var modes = defaultOptions(POWER, 'defaultmode', s.mode);
    var targets = defaultOptions(TARGET, 'defaulttarget', s.target);

    add(left,
      heading(say('setControls'), null),
      setRow('setKey', 'setKeyDesc', el('span', 'dm-kbd', s.key || say('keyNone'))),
      setRow('setLayout', 'setLayoutDesc', onOff('layoutcontrols', s.layout)),
      setRow('setActions', 'setActionsDesc', onOff('layoutactions', s.actions)),
      heading(say('tabPower'), null),
      setRow('setMode', 'setModeDesc', modes),
      setRow('setRange', 'setRangeDesc', stepper('proximityrange', s.range, function (v) { return say('meters', v); })));
    add(right,
      heading(say('setCombat'), null),
      setRow('setTarget', 'setTargetDesc', targets),
      setRow('setCrawler', 'setCrawlerDesc', stepper('crawlerdodge', s.crawler, percent)),
      setRow('setArmored', 'setArmoredDesc', stepper('armoredcrawlerdodge', s.armored, percent)),
      setRow('setRate', 'setRateDesc', stepper('attackrate', s.rate, function (v) { return v + 'x'; })),
      setRow('setWaves', 'setWavesDesc', onOff('wavework', s.waves)),
      heading(say('setUnlocks'), null),
      setRow('setDoors', 'setDoorsDesc', onOff('doorunlock', s.doors)),
      setRow('setWindows', 'setWindowsDesc', onOff('windowunlock', s.windows)),
      setRow('setForts', 'setFortsDesc', onOff('fortunlock', s.forts)));

    return add(el('div', 'dm-sgrid'), left, right);
  }

  function defaultOptions(setting, name, picked) {
    var seg = el('div', 'dm-seg');

    setting.names.forEach(function (choice) { seg.appendChild(option(choiceWord(setting, choice), 'set', name + '|' + choice, picked === choice)); });

    return seg;
  }

  function onOff(name, isOn) {
    return act(el('button', 'ex-sw' + (isOn ? ' on' : '')), 'set', name + '|' + (isOn ? '0' : '1'));
  }

  function percent(value) {
    return Math.round(value * 100) + '%';
  }

  function setRow(nameKey, descKey, control) {
    var label = add(el('div', 'dm-lbl'), el('b', '', say(nameKey)), el('small', '', say(descKey)));

    return add(el('div', 'ex-row dm-set'), label, control);
  }

  // Minus and plus send the value one step along; the plugin keeps it in range and redraws the tab with what it saved.
  function stepper(name, value, format) {
    var range = STEPS[name];
    var down = stepped(value - range.step);
    var up = stepped(value + range.step);

    return add(el('span', 'ex-step dm-stepper'),
      button('\u2212', 'set', name + '|' + down, value > range.min),
      el('b', '', format(value)),
      button('+', 'set', name + '|' + up, value < range.max));
  }

  // Two decimals at most, so 0.1 + 0.05 goes out as 0.15 and not 0.15000000000000002.
  function stepped(value) {
    return Math.round(value * 100) / 100;
  }

  function renderKeys() {
    var text = state.key ? say('keyClose', state.key) : say('escClose');

    if (ui.keys.textContent !== text) ui.keys.textContent = text;
  }

  // A defense row the page was last sent unchanged comes as its id alone; it is the row the page already holds, so the
  // one in the view shown now takes its place. An id with no such row (a view the page never got) is left out and the
  // whole view asked for again.
  function withHeldRows(data) {
    var list = data && data.defenses;

    if (!list) return data;

    var held = looked().ids;
    var isMissing = false;

    for (var i = 0; i < list.length; i++) {
      if (typeof list[i] !== 'string') continue;

      if (list[i] in held) list[i] = held[list[i]];
      else isMissing = true;
    }

    if (isMissing) {
      data.defenses = list.filter(function (row) { return typeof row !== 'string'; });
      send('resend');
    }

    return data;
  }

  function open(data) {
    build();
    state.data = withHeldRows(data) || state.data;
    state.isOpen = true;
    state.sel = null;
    state.row = null;
    state.cell = null;
    state.moving = null;
    state.asking = null;
    state.upgrading = null;
    state.query = '';
    state.limit = LIST_STEP;
    ui.status.textContent = '';
    ui.root.style.display = 'flex';
    render();
  }

  function setData(data) {
    state.data = withHeldRows(data) || state.data;

    if (state.isOpen) render();
  }

  function close() {
    state.isOpen = false;

    if (!ui) return;
    if (state.typing) state.typing.blur();

    ui.root.style.display = 'none';
  }

  function status(text) {
    build();
    clearBusy();

    // With the panel closed the plugin shows the line as an Exiled's Toolkit toast instead.
    if (state.isOpen) ui.status.textContent = text;
  }

  // Whether a game the panel can manage is loaded, and the key that opens the panel ('' when none): the HUD button is
  // only shown in such a game, and both it and the panel name the key.
  function live(isLive, key) {
    state.isLive = !!isLive;
    state.key = key || '';

    if (ui && state.isOpen) renderKeys();

    showHudState();
    noteBarChange();
  }

  // What the bar on the game's Layout screen draws from (the panel's own view), or null while Layout is not up.
  function layout(data) {
    state.layout = data || null;
    noteBarChange();
  }

  // The bar is drawn again only when something it shows changed, so the page check that follows leaves a bar that
  // still says the same thing in place.
  var barShows = null;
  var barWords = null;

  function noteBarChange() {
    var words = window.__sldefenseWords || ENGLISH;
    var data = state.layout;
    var shows = JSON.stringify([state.isLive, state.key, data ? [data.repairAll, data.clearAll, data.locked || null, data.note || null] : null]);

    if (shows === barShows && words === barWords) return;

    barShows = shows;
    barWords = words;
    layoutVersion++;
    refreshLayoutBar();
  }

  // Shown only in such a game, with the panel key and the tip in the game's language. The Toolkit puts the button first
  // in the tool column, where the game's buttons do not move, and puts it back whenever the HUD page is rebuilt. The
  // column hides itself in build mode, and the button with it.
  function showHudState() {
    if (!hud) return;

    hud.update({ shown: state.isLive, key: state.key, tip: say('tip') });
  }

  function noteHudPlaced() {
    if (!hasReportedHudPlaced) send('diag|HUD button placed in the tool column');
    hasReportedHudPlaced = true;
  }

  // The bar's view or the panel key changed: the Layout page shown now is handed over again at once.
  function refreshLayoutBar() {
    if (layoutPages) layoutPages.refresh();
  }

  // The look of Layout's buttons (its cancel button: dark plate, amber text and border, amber corner marks), so the bar
  // reads as part of that screen. The corner marks use the Layout page's own .corner rules.
  var LAYOUT_CSS = [
    '#dm-layout{position:fixed;top:24px;left:50%;transform:translateX(-50%);z-index:50;display:flex;flex-direction:column;align-items:center;gap:8px;pointer-events:none}',
    '#dm-layout .dm-lb-row{display:flex;gap:12px}',
    '#dm-layout .dm-lb-btn{position:relative;font-family:inherit;background-color:rgba(12,12,14,.8);border:1px solid rgba(235,163,8,.4);color:#EBA308;font-size:15px;font-weight:700;padding:10px 22px;cursor:pointer;letter-spacing:2px;white-space:nowrap;transition:background-color .15s,border-color .15s}',
    '#dm-layout .dm-lb-btn:hover:not(:disabled){background-color:rgba(235,163,8,.15);border-color:rgba(235,163,8,.7)}',
    '#dm-layout .dm-lb-btn:active:not(:disabled){background-color:rgba(235,163,8,.25)}',
    '#dm-layout .dm-lb-btn.dm-lb-danger:hover:not(:disabled){background-color:rgba(229,57,53,.18);border-color:rgba(229,57,53,.75);color:#ff8a80}',
    '#dm-layout .dm-lb-btn:disabled{opacity:.4;cursor:default}',
    '#dm-layout .dm-lb-note{position:relative;max-width:640px;text-align:center;padding:8px 18px;background-color:rgba(12,12,14,.75);border:1px solid rgba(235,163,8,.35);color:#EBA308;font-size:13px;font-weight:700;letter-spacing:1px;text-shadow:0 2px 8px rgba(0,0,0,.6)}'
  ].join('\n');

  // Handed the Layout page at every check of the Toolkit's page watch. The bar is drawn again only when its view or the
  // panel key changed, so the game's hover and click state on it is not reset every check, and it goes away whenever
  // Layout closes or the game is left. The bar is kept on the page's document, so a check with it in place, or with
  // nothing to show and nothing placed, searches nothing.
  function placeLayoutBar(doc) {
    var placed = doc.__dmLayoutBar;

    // The game drew the page again around it.
    if (placed && placed.isConnected !== true) placed = null;

    if (!state.layout || !state.isLive || !doc.body) {
      if (placed) placed.remove();

      doc.__dmLayoutBar = null;

      return;
    }

    if (placed && placed.getAttribute('data-version') === String(layoutVersion)) return;

    // A bar an older copy of this script left in the page is replaced, not doubled.
    var existing = placed || doc.getElementById(LAYOUT_ID);
    var bar = layoutBar(doc);

    etk.addStyle(doc, LAYOUT_STYLE_ID, LAYOUT_CSS);

    if (existing) existing.parentNode.replaceChild(bar, existing);
    else doc.body.appendChild(bar);

    doc.__dmLayoutBar = bar;

    if (!hasReportedLayoutPlaced) send('diag|Layout bar placed on the Layout screen');
    hasReportedLayoutPlaced = true;
  }

  // The same two buttons as the panel's top bar, plus one that opens the panel for the per-defense list. The row is
  // marked unity-interactive, as Layout marks its own buttons, so the page tells the game where it is and a click on
  // it, greyed buttons included, never falls through to the world behind. A greyed bar says why underneath it.
  function layoutBar(doc) {
    var data = state.layout;
    var isUnlocked = !data.locked;
    var bar = doc.createElement('div');
    var row = doc.createElement('div');
    var why = data.locked || data.note;

    bar.id = LAYOUT_ID;
    bar.setAttribute('data-version', String(layoutVersion));
    row.className = 'dm-lb-row unity-interactive';
    row.appendChild(layoutButton(doc, say('repairAll', data.repairAll), 'repairall', isUnlocked, ''));
    row.appendChild(layoutButton(doc, say('clearAll', data.clearAll), 'clearbroken', isUnlocked, 'dm-lb-danger'));
    row.appendChild(layoutButton(doc, state.key ? say('defenseListKey', state.key) : say('defenseList'), 'toggle', true, ''));
    row.addEventListener('click', onClick);
    bar.appendChild(row);

    if (why) {
      var note = doc.createElement('div');
      note.className = 'dm-lb-note';
      note.textContent = why;
      bar.appendChild(note);
    }

    return bar;
  }

  function layoutButton(doc, text, action, isEnabled, extraClass) {
    var node = doc.createElement('button');
    var corners = ['tl', 'tr', 'bl', 'br'];

    node.className = 'dm-lb-btn' + (extraClass ? ' ' + extraClass : '');
    node.setAttribute('data-act', action);

    if (!isEnabled) node.disabled = true;

    corners.forEach(function (corner) {
      var mark = doc.createElement('div');
      mark.className = 'corner ' + corner;
      node.appendChild(mark);
    });
    node.appendChild(doc.createTextNode(text));

    return node;
  }

  // Runs once the Toolkit's page API is there: at once when its script ran first, else when it runs.
  function startWithToolkit(api) {
    etk = api;

    if (ui) dressPanel();

    hud = etk.addHudButton({
      id: HUD_CLASS, order: DOCK_ORDER, icon: SHIELD_PATH, title: 'Defense Manager', tip: say('tip'), key: state.key, shown: state.isLive,
      onClick: function () { send('toggle'); },
      onPlace: noteHudPlaced
    });
    layoutPages = etk.watchPages(/BuildTips\.html/, placeLayoutBar, { everyCheck: true });
    send('ready');
  }

  window.__sldefense = { open: open, setData: setData, close: close, status: status, live: live, layout: layout };
  (window.ExiledToolkitReady = window.ExiledToolkitReady || []).push(startWithToolkit);
})();
