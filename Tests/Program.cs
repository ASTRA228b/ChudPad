using System.Security.Cryptography;
using System.Text;
using ChudPad.Core;
using ChudPad.Companions;
using Newtonsoft.Json;

int checks = WandChecks.Run();
void Check(bool valid, string name) { if (!valid) throw new Exception(name); checks++; }
var finger = new FingerPressGate();
var placementSettings = new PadSettings();
placementSettings.LeftPlacement.Side = .06f; placementSettings.LeftPlacement.Roll = 15; placementSettings.LeftPlacement.Size = .8f;
placementSettings.RightPlacement.Height = .04f;
var savedPlacement = PadFiles.Parse<PadSettings>(PadFiles.Serialize(placementSettings))!; savedPlacement.Normalize();
Check(savedPlacement.LeftPlacement.Side == .06f && savedPlacement.LeftPlacement.Roll == 15 && savedPlacement.LeftPlacement.Size == .8f && savedPlacement.RightPlacement.Height == .04f, "Per-hand placement survives settings serialization");
savedPlacement.Hand = PadHand.Right; savedPlacement.CurrentPlacement().Adjust(PalmAxis.Height, 1, false);
Check(Math.Abs(savedPlacement.RightPlacement.Height - .05f) < .00001f && savedPlacement.LeftPlacement.Side == .06f, "Placement adjustment affects only the selected hand");
var oldPlacement = PadFiles.Parse<PadSettings>("{}")!; oldPlacement.Normalize();
Check(oldPlacement.LeftPlacement.Size == 1 && oldPlacement.RightPlacement.Size == 1 && oldPlacement.LeftPlacement.Side == 0, "Older settings retain palm-side defaults");
var nullPlacement = PadFiles.Parse<PadSettings>("{\"LeftPlacement\":null,\"RightPlacement\":null}")!; nullPlacement.Normalize();
Check(nullPlacement.LeftPlacement.Size == 1 && nullPlacement.RightPlacement.Size == 1, "Null placement records recover safely");
var invalidPlacement = new PalmSettings { Side = 99, Height = -99, Distance = -99, Pitch = 999, Yaw = float.NaN, Roll = float.PositiveInfinity, Size = float.NaN };
invalidPlacement.Normalize();
Check(invalidPlacement.Side == 99 && invalidPlacement.Height == -99 && invalidPlacement.Distance == -99 && invalidPlacement.Pitch == 999 && invalidPlacement.Yaw == 0 && invalidPlacement.Roll == 0 && invalidPlacement.Size == 1, "Wide placement values survive normalization while invalid values recover");
var widePlacement = new PalmSettings { Side = float.MaxValue, Height = -float.MaxValue, Distance = -1000, Pitch = 7205, Yaw = -7205, Size = 50 };
widePlacement.Normalize();
Check(widePlacement.Side == PalmSettings.Maximum && widePlacement.Height == -PalmSettings.Maximum && widePlacement.Distance == -1000 && widePlacement.Size == 50, "Position and scale support the expanded finite range");
Check(PalmSettings.Angle(widePlacement.Pitch) == 5 && PalmSettings.Angle(widePlacement.Yaw) == -5 && PalmSettings.Angle(float.PositiveInfinity) == 0, "Large saved rotations produce bounded rendering angles");
var wideReloaded = PadFiles.Parse<PadSettings>(PadFiles.Serialize(new PadSettings { LeftPlacement = widePlacement }))!;
wideReloaded.Normalize();
Check(wideReloaded.LeftPlacement.Side == PalmSettings.Maximum && wideReloaded.LeftPlacement.Distance == -1000 && wideReloaded.LeftPlacement.Size == 50, "Wide placement values survive session serialization");
var minimumSize = new PalmSettings { Size = -1 }; minimumSize.Normalize();
Check(minimumSize.Size == .01f, "Very small pad sizes remain positive and invertible");
var finePlacement = new PalmSettings(); finePlacement.Adjust(PalmAxis.Side, 1, true); finePlacement.Adjust(PalmAxis.Yaw, -1, true); finePlacement.Adjust(PalmAxis.Size, -1, true);
Check(finePlacement.Side == .0025f && finePlacement.Yaw == -1 && finePlacement.Size == .99f, "Fine position, rotation and scale steps remain useful");
Check(Math.Abs(PalmPlacement.CenterX(PadHand.Left, .8f) + (PortraitLayout.Width / 2f + 2) * PalmPlacement.Scale * .8f + PalmPlacement.Gap) < .00001f, "Resizing keeps the nearest panel edge beside the palm");
Check(Math.Abs(PalmPlacement.CenterX(PadHand.Left) + (PortraitLayout.Width / 2f + 2) * PalmPlacement.Scale + PalmPlacement.Gap) < .00001f, "Left-hand pad sits beside the palm with a clear gap");
Check(Math.Abs(PalmPlacement.CenterX(PadHand.Right) + (PortraitLayout.Width / 2f + 2) * PalmPlacement.Scale + PalmPlacement.Gap) < .00001f, "Right-hand panel opens on the opposite, inward side of the palm");
foreach (float size in new[] { .01f, .5f, 1f, 2f, 50f })
{
    float rightEdge = PalmPlacement.CenterX(PadHand.Right, size) + (PortraitLayout.Width / 2f + 2) * PalmPlacement.Scale * size;
    Check(rightEdge <= -PalmPlacement.Gap + .0001f, "Right-hand panel frame stays clear of the palm at size " + size);
}
Check(PalmPlacement.OffsetX(PadHand.Right, 1, .1f) < PalmPlacement.CenterX(PadHand.Right), "Positive Side moves the right panel farther along its new side");
Check(PalmPlacement.ShowContact(.029f, 1, true) && PalmPlacement.ShowContact(-.029f, 1, true), "Contact marker appears near either face of the panel");
Check(!PalmPlacement.ShowContact(.031f, 1, true) && !PalmPlacement.ShowContact(.001f, 1, false), "Contact marker stays hidden far from the panel or outside its bounds");
Check(PalmPlacement.ShowContact(.05f, 2, true) && !PalmPlacement.ShowContact(float.NaN, 1, true) && !PalmPlacement.ShowContact(0, float.PositiveInfinity, true), "Pointer proximity scales with the hand and rejects invalid geometry");
Check(!finger.Tick(1), "Opening with finger already touching does not activate a button");
Check(!finger.Tick(0) && finger.Tick(1), "Finger contact activates after leaving and returning");
Check(!finger.Tick(1) && !finger.Tick(1), "Resting finger does not repeatedly press");
Check(finger.Tick(2) && !finger.Tick(2), "Sliding to a different button activates it once");
Check(!finger.Tick(0) && finger.Tick(1), "Fresh contact rearms");
finger.Reset(); Check(!finger.Tick(1), "Hand changes and reopening require a fresh touch");

var selection = new SelectionGate();
Check(!selection.Tick(true, false) && !selection.Tick(true, false), "Opening with trigger held cannot select");
Check(!selection.Tick(false, false) && selection.Tick(true, false), "Released input arms one selection");
Check(!selection.Tick(true, false), "Held input cannot repeatedly select");
selection.Tick(false, true);
Check(!selection.Tick(true, true) && !selection.Tick(true, false), "Panel click consumed before moving over player");
selection.Tick(false, false);
selection.Reset();
Check(!selection.Tick(true, false), "Reopening requires release again");
selection.Tick(false, false);
Check(selection.Tick(true, false), "Selection works after reopening and releasing");
Check(DesktopPlacement.X == -.12f && DesktopPlacement.Y == -.02f && DesktopPlacement.Distance == .8f, "Desktop anchor follows ChudOS base placement");
foreach (float aspect in new[] { .75f, 1.333f, 1.778f, 2.333f })
foreach (float height in new[] { 520f, 760f })
{
    float halfHeight = .8f * MathF.Tan(60f * .5f * MathF.PI / 180);
    float fit = DesktopPlacement.Scale(halfHeight, aspect, height);
    Check(fit > 0 && Math.Abs(DesktopPlacement.X) + fit * (PortraitLayout.Width / 2 + PortraitLayout.TabOutset) <= halfHeight * aspect * .901f && Math.Abs(DesktopPlacement.Y) + fit * height / 2 <= halfHeight * .901f, "Desktop panel and dock fit viewport: " + aspect + "/" + height);
}
Check(DesktopPlacement.Scale(float.NaN, 1, 520) == .0005f && DesktopPlacement.Scale(.4f, float.PositiveInfinity, 520) == .0005f && DesktopPlacement.Scale(.4f, 1, float.NaN) == .0005f, "Invalid camera sizing uses finite fallback");

foreach (float aspect in new[] { .75f, 1.333f, 1.778f, 2.333f })
foreach (float height in new[] { 520f, 760f })
{
    float halfHeight = .8f * MathF.Tan(60f * .5f * MathF.PI / 180);
    float fit = DesktopPlacement.Scale(halfHeight, aspect, height, true);
    float x = DesktopPlacement.CenterX(halfHeight, aspect, fit);
    float left = x - (PortraitLayout.Width / 2f + PortraitLayout.TabOutset) * fit;
    float right = x + PortraitLayout.Width / 2f * fit;
    Check(left > 0 && right <= halfHeight * aspect * .901f, "Split pad and dock stay in right pane: " + aspect + "/" + height);
}

float desktopHalfHeight = .8f * MathF.Tan(60f * .5f * MathF.PI / 180);
foreach (float height in new[] { 520f, 760f })
{
    float fit = DesktopPlacement.Scale(desktopHalfHeight, 16f / 9, height, true);
    Check(fit > .00065f && fit * height >= desktopHalfHeight * 1.2f, "Desktop pad uses available pane instead of VR scale cap");
    float resized = DesktopPlacement.Scale(desktopHalfHeight * 2, 16f / 9, height, true);
    Check(Math.Abs(resized * height / (4 * desktopHalfHeight) - fit * height / (2 * desktopHalfHeight)) < .025f, "Desktop panel keeps screen coverage when camera projection changes");
}

bool Inside(PadBox box) => box.X >= 0 && box.Y >= 0 && box.Width > 0 && box.Height > 0 && box.X + box.Width <= PortraitLayout.Width && box.Y + box.Height <= PortraitLayout.Height;
bool Overlap(PadBox a, PadBox b) => a.X < b.X + b.Width && a.X + a.Width > b.X && a.Y < b.Y + b.Height && a.Y + a.Height > b.Y;
Check(PortraitLayout.Height > PortraitLayout.Width * 1.5f, "Pad has a portrait aspect ratio");
Check(Inside(PortraitLayout.Content) && Inside(PortraitLayout.Footer), "Content and footer fit portrait surface");
var navigation = Enumerable.Range(0, 8).Select(PortraitLayout.Nav).ToArray();
var actions = Enumerable.Range(0, 8).Select(PortraitLayout.Action).ToArray();
for (int i = 0; i < 8; i++)
{
    var rail = PortraitLayout.Sidebar;
    Check(navigation[i].X >= rail.X && navigation[i].X + navigation[i].Width <= rail.X + rail.Width && navigation[i].Y >= rail.Y && navigation[i].Y + navigation[i].Height <= rail.Y + rail.Height && Inside(actions[i]), "Tabs fit their separate sidebar and actions fit surface: " + i);
    Check(actions[i].X == actions[0].X && actions[i].Width == actions[0].Width && !Overlap(actions[i], PortraitLayout.Content) && !Overlap(actions[i], PortraitLayout.Footer), "Full-width actions do not obscure content/footer: " + i);
    for (int j = i + 1; j < 8; j++) Check(!Overlap(navigation[i], navigation[j]) && !Overlap(actions[i], actions[j]), "Portrait controls do not overlap: " + i + "/" + j);
}
Check(navigation.All(n => !Overlap(n, PortraitLayout.Content) && actions.All(a => !Overlap(n, a))) && actions.Min(b => b.Y) > PortraitLayout.Content.Y + PortraitLayout.Content.Height, "External tabs do not cover details or actions");
foreach (float extent in new[] { 70f, 100f, 228f, 266f })
foreach (bool scrolling in new[] { false, true })
for (int count = 0; count <= 8; count++)
{
    float height = PortraitLayout.PanelHeight(count, extent, scrolling);
    float lastActionBottom = PortraitLayout.ActionTop(extent, scrolling) + Math.Max(0, count - 1) * 38 + (count > 0 ? 32 : 0);
    Check(height >= PortraitLayout.MinHeight && height <= PortraitLayout.Height && lastActionBottom <= height - 42, "Compact panel fits active actions and footer: " + extent + "/" + scrolling + "/" + count);
}
Check(PortraitLayout.PanelHeight(4, 308, false) >= PortraitLayout.ActionTop(308, false) + 3 * 38 + 32 + 42, "Compact editing layout retains keyboard and input actions");
Check(PortraitLayout.Sidebar.X + PortraitLayout.Sidebar.Width < 0 && PortraitLayout.Sidebar.Y + PortraitLayout.Sidebar.Height < PortraitLayout.MinHeight, "Sidebar has a physical gap from the main panel");
foreach (float extent in new[] { 70f, 228f, 266f })
for (int count = 0; count <= 8; count++)
for (int list = 0; list <= count; list++)
{
    var boxes = Enumerable.Range(0, count).Select(i => PortraitLayout.CompactAction(i, list, extent, true)).ToArray();
    float height = PortraitLayout.PanelHeight(PortraitLayout.Rows(count, list), extent, true);
    Check(boxes.All(b => Inside(b) && b.Y + b.Height <= height - 42) && boxes.SelectMany((b, i) => boxes.Skip(i + 1).Select(other => !Overlap(b, other))).All(ok => ok), "Mixed list/grid action geometry: " + extent + "/" + count + "/" + list);
}

foreach (PadTheme theme in PadTheme.Builtins) Check(theme.Valid(), "Built-in theme: " + theme.Name);
foreach (string bad in new[] { "", "#FF", "ffffff", "#GGFFFF", "#12345678", "#12345 ", "<script>" }) Check(!PadTheme.ValidColor(bad), "Reject color " + bad);
foreach (string good in new[] { "#000000", "#FFFFFF", "#aBc123" }) Check(PadTheme.ValidColor(good), "Accept color " + good);
Check(!new PadTheme { Accent = null! }.Valid(), "Null theme color");
Check(!new PadTheme { Name = "" }.Valid(), "Empty theme name");

Check(RoomCode.Normalize(" chudos ") == "CHUDOS", "Room normalization");
foreach (string bad in new[] { "", " ", "A B", "../ABC", "A\nB", "https://x", "ABCDEFGHIJK", "<b>ABC" }) Check(RoomCode.Normalize(bad) == "", "Reject room " + bad);
Check(RoomCode.Normalize("0123456789") == "0123456789", "Ten-character room");

var settings = new PadSettings { LastPage = (PadPage)999, Hand = (PadHand)9, MicrophoneMode = (MicMode)99, VoiceVolume = float.NaN, SoundVolume = 9, OtherVoiceVolume = -2 };
settings.FavoriteRooms = new() { " abc ", "ABC", "bad/path", "123" };
settings.Notes["player"] = new string('x', 800); settings.Normalize();
Check(settings.LastPage == PadPage.Home && settings.Hand == PadHand.Left && settings.MicrophoneMode == MicMode.Normal, "Invalid enums reset");
Check(settings.VoiceVolume == 0 && settings.SoundVolume == 1 && settings.OtherVoiceVolume == 0, "Finite volume bounds");
Check(settings.FavoriteRooms.SequenceEqual(new[] { "ABC", "123" }), "Favorites canonical and unique");
Check(settings.Notes["player"].Length == 500, "Notes bounded");
Check(!settings.CameraIntegration && !settings.SharePresence && !settings.AnnounceClients, "Integration/privacy defaults off");

var definitions = PadFiles.Parse<DefinitionSet>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "definitions.json")))!;
Check(definitions.Valid(), "Embedded definition schema");
Check(definitions.Rules.Count == 84 && definitions.Rules.Select(r => r.Client).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 72, "Known database contains 84 rules for 72 names");
Check(ClientChecker.Names(new[] { new ClientObservation { Client = "MonkePhone" }, new ClientObservation { Client = "monkephone" }, new ClientObservation { Client = "Grate" } }).SequenceEqual(new[] { "Grate", "MonkePhone" }), "Aliases counted once and names sorted");
var aliasMatches = ClientChecker.Inspect(definitions, new Dictionary<string, string> { ["MP25"] = "1", ["monkephone"] = "1" });
Check(aliasMatches.Length == 2 && ClientChecker.Names(aliasMatches).Length == 1, "Retain alias evidence without doubling mod count");
Check(ClientChecker.Inspect(definitions, new Dictionary<string, string> { ["grateversion"] = "1" }).Length == 0, "Photon property casing is exact");
Check(ClientChecker.Inspect(definitions, new Dictionary<string, string>()).Length == 0, "Unknown client not accused");
var indexed = new MarkerIndex(definitions);
Check(PlatformInfo.Read("Steam", "Quest").Name == "Steam" && PlatformInfo.Read("Steam", "Quest").Source == "Game-reported", "Native platform takes precedence");
Check(PlatformInfo.Read("Unknown", "Quest").Source == "Advertised, unverified", "Fallback platform clearly attributed");
Check(PlatformInfo.Read(null, null).Name == "Unknown" && PlatformInfo.Read("unknown", "false").Name == "Unknown", "Absent platform does not imply hardware");
Check(PlatformInfo.Read("Steam\nVR", null).Name == "SteamVR" && PlatformInfo.Read(new string('X', 100), null).Name.Length <= 40, "Platform display bounded and control characters stripped");
Check(indexed.Inspect(new Dictionary<string, string> { ["barkversion"] = "1.5" }).Single().Client == "Bark", "Community-listed exact marker");
Check(indexed.Inspect(new Dictionary<string, string> { ["barkversion"] = "false", ["genesis"] = "", ["Seralyth"] = "null" }).Length == 0, "Inactive presence markers do not count");
Check(indexed.Inspect(new Dictionary<string, string> { ["not-barkversion"] = "1" }).Length == 0, "No broad substring guesses");
Check(indexed.Unmatched(new Dictionary<string, string> { ["fps"] = "144", ["platform"] = "Steam", ["barkversion"] = "1", ["new-property"] = "x" }).SequenceEqual(new[] { "new-property" }), "Unknown keys separated from known and game metadata");
var snapshotSet = new DefinitionSet { Revision = "snapshot", Rules = new() { new() { Id = "snapshot", Client = "Original", Property = "marker" } } };
var snapshotIndex = new MarkerIndex(snapshotSet);
snapshotSet.Rules[0].Client = "Changed";
Check(snapshotIndex.Inspect(new Dictionary<string, string> { ["marker"] = "1" }).Single().Client == "Original", "Compiled database owns its rule snapshot");
Check(indexed.Unmatched(Enumerable.Range(0, 100).ToDictionary(i => "unknown-" + i, _ => "x")).Length == 32, "Unknown key list bounded");
foreach (ClientRule rule in definitions.Rules)
{
    var observations = ClientChecker.Inspect(definitions, new Dictionary<string, string> { [rule.Property] = rule.Match == "equals" ? rule.Value : "1.0" });
    Check(observations.Any(o => o.RuleId == rule.Id && o.Kind.Contains("unverified")), "Advertised marker evidence: " + rule.Id);
    Check(observations.All(o => o.Revision == definitions.Revision && o.Source.Length > 0), "Evidence provenance: " + rule.Id);
    if (rule.Match == "equals") Check(ClientChecker.Inspect(definitions, new Dictionary<string, string> { [rule.Property] = "false" }).Length == 0, "False flag is not detection");
}
var invalid = new DefinitionSet { Revision = "bad", Rules = new() { new() { Id = "a", Client = "A", Property = "x", Match = "execute" } } };
Check(!invalid.Valid(), "No executable match types");
Check(ClientChecker.Inspect(invalid, new Dictionary<string, string> { ["x"] = "a" }).Length == 0, "Invalid set cannot inspect");
Check(!new DefinitionSet { Revision = null! }.Valid(), "Null definition revision");
Check(!new ClientRule { Id = null! }.Valid(), "Null rule ID");
Check(!new DefinitionSet { Revision = "x", Rules = new() { null! } }.Valid(), "Null rule rejected");
var many = new DefinitionSet { Revision = "x", Rules = Enumerable.Range(0, 70).Select(i => new ClientRule { Id = i.ToString(), Client = "X", Property = "x" }).ToList() };
Check(ClientChecker.Inspect(many, new Dictionary<string, string> { ["x"] = "1" }).Length == 64, "Observation cap");
many.Rules.Add(many.Rules[0]); Check(!many.Valid(), "Duplicate rules rejected");
var props = ClientChecker.BoundedProperties(new[] { new KeyValuePair<string, object>("x", true), new("oversize", new string('x', 257)), new("arbitrary", new object()), new("int", 3) });
Check(props["x"] == "true" && props["int"] == "3" && !props.ContainsKey("oversize") && !props.ContainsKey("arbitrary"), "Bounded primitive metadata only");
Check(ClientChecker.BoundedProperties(Enumerable.Range(0, 400).Select(i => new KeyValuePair<string, object>(i.ToString(), "x"))).Count == 256, "Property cap");

var buffer = new DownloadBuffer(6);
Check(buffer.Append(Encoding.UTF8.GetBytes("abc"), 3), "First download chunk");
Check(buffer.Append(Encoding.UTF8.GetBytes("def"), 3) && buffer.Text() == "abcdef", "Exact download boundary");
Check(!buffer.Append(new byte[1], 1) && buffer.Overflow && buffer.Count == 6, "Overflow stops before allocation/write");
Check(!buffer.Append(Array.Empty<byte>(), 0), "Overflow cannot resume");
Check(!new DownloadBuffer(10).Append(new byte[1], 2), "Malformed chunk rejected");
var utf8 = new DownloadBuffer(10); utf8.Append(new byte[] { 0xC3, 0x28 }, 2);
try { utf8.Text(); Check(false, "Invalid UTF8 rejected"); } catch (DecoderFallbackException) { Check(true, "Invalid UTF8 rejected"); }

using (RSA rsa = RSA.Create(2048))
{
    string body = JsonConvert.SerializeObject(definitions);
    byte[] bytes = Encoding.UTF8.GetBytes(body);
    var envelope = new SignedDefinitionEnvelope { Payload = Convert.ToBase64String(bytes), Signature = Convert.ToBase64String(rsa.SignData(bytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)) };
    string key = Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo());
    Check(SignedDefinitions.Verify(envelope, key) == body, "Signed feed verifies");
    envelope.Payload = Convert.ToBase64String(Encoding.UTF8.GetBytes(body + " "));
    Check(SignedDefinitions.Verify(envelope, key) == null, "Tampering rejected");
    Check(SignedDefinitions.Verify(envelope, "bad key") == null, "Bad public key rejected");
    Check(SignedDefinitions.Verify(new() { Payload = null! }, key) == null, "Null envelope payload rejected");
    Check(SignedDefinitions.Verify(new() { Signature = null! }, key) == null, "Null signature rejected");
    Check(SignedDefinitions.Verify(new() { Payload = new string('a', 350001) }, key) == null, "Oversize envelope rejected");
}

PadFiles.Root = Path.Combine(Path.GetTempPath(), "ChudPad-checks-" + Guid.NewGuid().ToString("N"));
PadFiles.Write("placement.json", placementSettings);
var diskPlacement = PadFiles.Read<PadSettings>("placement.json")!; diskPlacement.Normalize();
Check(diskPlacement.LeftPlacement.Roll == 15 && diskPlacement.LeftPlacement.Size == .8f && diskPlacement.RightPlacement.Height == .04f, "Saved per-hand calibration reloads from disk for another session");
PadFiles.Write("settings.json", settings);
Check(PadFiles.Read<PadSettings>("settings.json")!.Notes["player"].Length == 500, "Settings persistence");
settings.Theme = "Rose"; PadFiles.Write("settings.json", settings);
Check(PadFiles.Read<PadSettings>("settings.json")!.Theme == "Rose", "Atomic replacement");
Check(PadFiles.Read<PadSettings>("settings.json", 1) == null, "File size cap");
Check(PadFiles.Parse<PadSettings>(new string(' ', 262145)) == null, "JSON size cap");
var typed = PadFiles.Parse<PadSettings>("{\"$type\":\"System.IO.FileInfo, mscorlib\",\"Theme\":\"Astra\"}");
Check(typed?.Theme == "Astra", "Type metadata never activates external types");

Check(!CastBridge.Available, "No phantom camera provider");
Check(!CastBridge.Send(CameraAction.Activate, 0, "", out _), "No provider cannot start camera");
Check(CastBridge.Status().Message.Contains("not installed"), "Missing provider explained");
var fake = new FakeCamera(); Check(CastBridge.Register(fake), "Camera connects");
Check(!CastBridge.Register(new FakeCamera()), "Second provider cannot steal ownership");
Check(!CastBridge.Send((CameraAction)999, 1, "", out _), "Unknown camera command rejected");
Check(!CastBridge.Send(CameraAction.SetFov, float.NaN, "", out _), "Non-finite camera command rejected");
Check(!CastBridge.Send(CameraAction.Activate, 0, new string('x', 129), out _), "Target ID bounded");
Check(CastBridge.Send(CameraAction.SetFov, 75, "target", out _) && fake.Last == CameraAction.SetFov, "Camera command dispatch");
CastBridge.Unregister(new FakeCamera()); Check(CastBridge.Available, "Wrong owner cannot disconnect provider");
fake.Throw = true; Check(!CastBridge.Send(CameraAction.Stop, 0, "", out _), "Failing provider contained");
Check(!CastBridge.Available, "Failing provider disconnects");
object? token = CastBridge.Register(1, "test", request => request.Contains("Status") ? "{\"Mode\":\"Chase\",\"Fov\":9999}" : "{\"Success\":true,\"Message\":\"Accepted\"}", () => null);
Check(token != null, "Optional JSON bridge connects without ChudCast project");
Check(CastBridge.Status().Mode == "Chase" && CastBridge.Status().Fov == 140, "Provider status is bounded");
Check(CastBridge.Send(CameraAction.Reset, 0, "", out string message) && message == "Accepted", "JSON bridge command reply");
CastBridge.Unregister(token!); Check(!CastBridge.Available, "JSON bridge disconnects");
Check(CastBridge.Register(9, "test", _ => "{}", () => null) == null, "Unknown bridge protocol rejected");
Console.WriteLine($"PASS: {checks} checks. No live Unity or microphone simulation.");

sealed class FakeCamera : ICastProvider
{
    public int Protocol => 1;
    public string Version => "test";
    public bool Throw;
    public CameraAction Last;
    public CastStatus ReadStatus() => new() { Mode = "Chase" };
    public bool TryCommand(CameraAction action, float value, string targetId, out string message) { if (Throw) throw new Exception(); Last = action; message = "Accepted"; return true; }
}
