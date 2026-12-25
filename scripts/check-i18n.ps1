<#
.SYNOPSIS
    Localization guard for CyberWall.

.DESCRIPTION
    Fails when the six shipped languages drift apart. The checks are:

      1. Every language in src/CyberWall.Common/I18n/Languages.cs has a catalog
         under src/CyberWall.Common/I18n/Locales and no extra catalog exists.
      2. Every catalog has exactly the reference key set.
      3. No catalog value is empty or whitespace.
      4. Placeholders ({0}, {1}, ...) appear in the same order in every catalog.
      5. Every catalog key is referenced by the code or by a XAML binding, so a
         rename cannot leave a key translating a feature that no longer exists.
      6. No XAML attribute that renders text keeps a literal value, including
         AutomationProperties.Name and HelpText, which screen readers announce.
      7. CyberWall.iss declares the same languages as the registry, each with a
         [CustomMessages] block containing all seven messages, and the language
         dialog is not suppressed.

    The language list is read from Languages.cs, never duplicated here, so the
    guard and the runtime cannot disagree.

    Output follows the suite contract shared with CyberPaste's check-i18n.cjs:
    one final block "Localization: N problem(s) found:" followed by
    "  <category padded to 32> <count>", most frequent first.

.PARAMETER Root
    Repository root. Defaults to the parent of the scripts folder. Used by the
    guard's own fault-injection check.

.EXAMPLE
    powershell -NoProfile -File scripts/check-i18n.ps1
#>
[CmdletBinding()]
param(
    [string]$Root
)

$ErrorActionPreference = 'Stop'

if (-not $Root) {
    $Root = Split-Path -Parent $PSScriptRoot
}
$Root = [System.IO.Path]::GetFullPath($Root)

$registryPath = Join-Path $Root 'src\CyberWall.Common\I18n\Languages.cs'
$localesDir = Join-Path $Root 'src\CyberWall.Common\I18n\Locales'
$installerPath = Join-Path $Root 'CyberWall.iss'
$requiredMessages = @(
    'CreateShortcutGroup',
    'CyberWallShortcut',
    'OptionsGroup',
    'RunAtStartup',
    'CloseBeforeUninstall',
    'StopServiceBeforeUninstall',
    'ServiceStatusUnknownBeforeUninstall'
)

$script:Failures = [ordered]@{}
$script:Checked = [ordered]@{
    Languages = 0
    Catalogs = 0
    Keys = 0
    InstallerLanguages = 0
    InstallerMessages = 0
}

function Add-Failure {
    param(
        [string]$Category,
        [int]$Count = 1
    )
    if ($Count -le 0) {
        return
    }
    if ($script:Failures.Contains($Category)) {
        $script:Failures[$Category] = $script:Failures[$Category] + $Count
    }
    else {
        $script:Failures[$Category] = $Count
    }
}

function Write-Detail {
    param([string]$Message)
    Write-Host "i18n:check: $Message"
}

function Read-Utf8Text {
    param([string]$Path)
    return [System.IO.File]::ReadAllText($Path, [System.Text.Encoding]::UTF8)
}

function Get-SectionBody {
    param(
        [string]$Text,
        [string]$Name
    )
    $pattern = '(?ms)^[ \t]*\[' + [regex]::Escape($Name) + '\]\s*$(?<body>.*?)(?=^[ \t]*\[|\z)'
    $match = [regex]::Match($Text, $pattern)
    if ($match.Success) {
        return $match.Groups['body'].Value
    }
    return ''
}

function Get-NewLangField {
    param(
        [string]$Body,
        [string]$Name
    )
    $pattern = '\b' + [regex]::Escape($Name) + '\s*:\s*@?"(?<value>[^"]*)"'
    $match = [regex]::Match($Body, $pattern)
    if ($match.Success) {
        return $match.Groups['value'].Value
    }
    return $null
}

<#
    Reads the registry. Returns objects with Name (the C# property), Code,
    EnglishName, NativeName, InnoName and InnoMessagesFile, in file order.
#>
function Get-RegistryLanguages {
    param([string]$Path)

    $text = Read-Utf8Text $Path
    # The body runs to the closing `);` of the constructor. It cannot stop at the
    # first `)`: a native name such as "Português (Brasil)" contains one.
    $pattern = '(?s)public\s+static\s+Lang\s+(?<name>\w+)\s*\{\s*get;\s*\}\s*=\s*new\((?<body>.*?)\)\s*;'
    $languages = @()
    foreach ($match in [regex]::Matches($text, $pattern)) {
        $body = $match.Groups['body'].Value
        $languages += [pscustomobject]@{
            Name             = $match.Groups['name'].Value
            Code             = Get-NewLangField $body 'code'
            EnglishName      = Get-NewLangField $body 'englishName'
            NativeName       = Get-NewLangField $body 'nativeName'
            InnoName         = Get-NewLangField $body 'innoName'
            InnoMessagesFile = Get-NewLangField $body 'innoMessagesFile'
        }
    }

    # The All list is what the app actually offers; a definition missing from it
    # would be a language the installer and catalogs know and the UI does not.
    $allMatch = [regex]::Match($text, '(?s)All\s*\{\s*get;\s*\}\s*=\s*\[(?<list>[^\]]*)\]')
    if ($allMatch.Success) {
        $listed = @($allMatch.Groups['list'].Value -split ',' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
        $defined = @($languages | ForEach-Object { $_.Name })
        foreach ($name in $listed) {
            if ($defined -notcontains $name) {
                Write-Detail "Languages.All lists '$name', which is not defined in the registry."
                Add-Failure 'Registry inconsistencies'
            }
        }
        foreach ($name in $defined) {
            if ($listed -notcontains $name) {
                Write-Detail "Registry defines '$name' but Languages.All does not list it."
                Add-Failure 'Registry inconsistencies'
            }
        }
    }

    $defaultMatch = [regex]::Match($text, 'Default\s*=>\s*(?<name>\w+)')
    $defaultName = $null
    if ($defaultMatch.Success) {
        $defaultName = $defaultMatch.Groups['name'].Value
    }

    return [pscustomobject]@{
        Languages = $languages
        Default   = $defaultName
    }
}

<#
    Reads one catalog into an ordinal dictionary. Returns $null when the file
    does not exist and throws a descriptive message when it is not valid JSON.
#>
function Read-Catalog {
    param([string]$Path)

    if (-not (Test-Path -LiteralPath $Path)) {
        return $null
    }

    $text = Read-Utf8Text $Path
    $parsed = $null
    try {
        $parsed = ConvertFrom-Json -InputObject $text
    }
    catch {
        throw "cannot parse JSON: $($_.Exception.Message)"
    }

    $map = [System.Collections.Generic.Dictionary[string, string]]::new([System.StringComparer]::Ordinal)
    foreach ($property in $parsed.PSObject.Properties) {
        if ($property.Value -isnot [string]) {
            throw "key '$($property.Name)' is not a string"
        }
        if ($map.ContainsKey($property.Name)) {
            throw "duplicate key '$($property.Name)'"
        }
        $map[$property.Name] = $property.Value
    }
    return , $map
}

function Get-PlaceholderSignature {
    param([string]$Text)
    $values = @()
    foreach ($match in [regex]::Matches($Text, '\{\d+\}')) {
        $values += $match.Value
    }
    return ($values -join ',')
}

function Format-Sample {
    param([string[]]$Items, [int]$Limit = 8)
    $shown = @($Items | Select-Object -First $Limit)
    $text = $shown -join ', '
    if ($Items.Count -gt $Limit) {
        $text += " (+$($Items.Count - $Limit) more)"
    }
    return $text
}

function Print-Summary {
    if ($script:Failures.Count -eq 0) {
        return
    }

    $total = 0
    $entries = @()
    $order = 0
    foreach ($category in $script:Failures.Keys) {
        $count = $script:Failures[$category]
        $total += $count
        $entries += [pscustomobject]@{ Name = $category; Count = $count; Order = $order }
        $order++
    }

    Write-Host ''
    Write-Host "Localization: $total problem(s) found:"
    $sorted = $entries |
        Sort-Object -Property @{ Expression = { $_.Count }; Descending = $true },
                              @{ Expression = { $_.Order }; Descending = $false }
    foreach ($entry in $sorted) {
        Write-Host ('  {0,-32} {1}' -f $entry.Name, $entry.Count)
    }
}

# ---------------------------------------------------------------------------
# Inputs. Missing files are reported as coverage failures: the guard refuses to
# call an empty scan clean.
# ---------------------------------------------------------------------------

if (-not (Test-Path -LiteralPath $registryPath)) {
    Write-Host "i18n:check: registry not found at $registryPath"
    Add-Failure 'Guard coverage'
}
if (-not (Test-Path -LiteralPath $localesDir)) {
    Write-Host "i18n:check: locales folder not found at $localesDir"
    Add-Failure 'Guard coverage'
}
if (-not (Test-Path -LiteralPath $installerPath)) {
    Write-Host "i18n:check: installer script not found at $installerPath"
    Add-Failure 'Guard coverage'
}
if ($script:Failures.Count -gt 0) {
    Print-Summary
    exit 1
}

$registry = Get-RegistryLanguages $registryPath
$languages = @($registry.Languages)
$script:Checked.Languages = $languages.Count

if ($languages.Count -eq 0) {
    Write-Host "i18n:check: the registry declares no language; the catalog walk would be vacuous."
    Add-Failure 'Guard coverage'
}
if (-not $registry.Default) {
    Write-Host "i18n:check: the registry does not declare Default."
    Add-Failure 'Guard coverage'
}
if ($registry.Default) {
    $defaultNames = @($languages | ForEach-Object { $_.Name })
    if ($defaultNames -notcontains $registry.Default) {
        Write-Host "i18n:check: Default points at '$($registry.Default)', which is not a registry language."
        Add-Failure 'Guard coverage'
    }
}
if ($script:Failures.Count -gt 0) {
    Print-Summary
    exit 1
}

foreach ($language in $languages) {
    if (-not $language.Code -or -not $language.InnoName -or -not $language.InnoMessagesFile) {
        Write-Detail "registry entry '$($language.Name)' is missing code, innoName or innoMessagesFile."
        Add-Failure 'Registry inconsistencies'
    }
}

# ---------------------------------------------------------------------------
# Catalogs.
# ---------------------------------------------------------------------------

$catalogs = [ordered]@{}
$expectedFiles = @()
foreach ($language in $languages) {
    if (-not $language.Code) {
        continue
    }
    $fileName = $language.Code + '.json'
    $expectedFiles += $fileName
    $path = Join-Path $localesDir $fileName
    try {
        $catalog = Read-Catalog $path
    }
    catch {
        Write-Detail "$fileName is invalid: $($_.Exception.Message)"
        Add-Failure 'Invalid catalogs'
        continue
    }
    if ($null -eq $catalog) {
        Write-Detail "$fileName is missing for language '$($language.Code)'."
        Add-Failure 'Missing catalogs'
        continue
    }
    $catalogs[$language.Code] = $catalog
}

foreach ($file in Get-ChildItem -LiteralPath $localesDir -Filter '*.json' -File) {
    if ($expectedFiles -notcontains $file.Name) {
        Write-Detail "$($file.Name) does not belong to any registry language."
        Add-Failure 'Unexpected catalogs'
    }
}

$defaultCode = $null
foreach ($language in $languages) {
    if ($language.Name -eq $registry.Default) {
        $defaultCode = $language.Code
    }
}

$reference = $null
if ($defaultCode -and $catalogs.Contains($defaultCode)) {
    $reference = $catalogs[$defaultCode]
}
elseif ($catalogs.Count -gt 0) {
    foreach ($code in $catalogs.Keys) {
        $reference = $catalogs[$code]
        break
    }
}

if ($null -eq $reference) {
    Write-Host "i18n:check: no catalog could be read; the key and placeholder checks cannot run."
    Add-Failure 'Guard coverage'
    Print-Summary
    exit 1
}

$referenceKeys = @($reference.Keys)
$script:Checked.Keys = $referenceKeys.Count
$script:Checked.Catalogs = $catalogs.Count

foreach ($code in $catalogs.Keys) {
    $catalog = $catalogs[$code]

    $missing = @($referenceKeys | Where-Object { -not $catalog.ContainsKey($_) })
    if ($missing.Count -gt 0) {
        Write-Detail "$code.json is missing $($missing.Count) key(s): $(Format-Sample $missing)"
        Add-Failure 'Key set mismatch' $missing.Count
    }

    $extra = @($catalog.Keys | Where-Object { -not $reference.ContainsKey($_) })
    if ($extra.Count -gt 0) {
        Write-Detail "$code.json has $($extra.Count) key(s) the reference does not: $(Format-Sample $extra)"
        Add-Failure 'Key set mismatch' $extra.Count
    }

    $empty = @()
    $badPlaceholders = @()
    foreach ($key in $catalog.Keys) {
        $value = $catalog[$key]
        if ([string]::IsNullOrWhiteSpace($value)) {
            $empty += $key
            continue
        }
        if ($reference.ContainsKey($key)) {
            $expected = Get-PlaceholderSignature $reference[$key]
            $actual = Get-PlaceholderSignature $value
            if ($expected -cne $actual) {
                $badPlaceholders += $key
            }
        }
    }

    if ($empty.Count -gt 0) {
        Write-Detail "$code.json has $($empty.Count) empty value(s): $(Format-Sample $empty)"
        Add-Failure 'Empty translations' $empty.Count
    }
    if ($badPlaceholders.Count -gt 0) {
        Write-Detail "$code.json has $($badPlaceholders.Count) placeholder mismatch(es): $(Format-Sample $badPlaceholders)"
        Add-Failure 'Placeholder mismatch' $badPlaceholders.Count
    }
}

# ---------------------------------------------------------------------------
# Dead keys.
# ---------------------------------------------------------------------------

# A catalog entry nothing reads is dead weight: it keeps translating a feature
# that no longer exists and hides renames, because a stale key and a missing one
# look the same in the UI. Code reads keys as "Key"; XAML reads them as [Key]
# inside a binding, so both forms count as a use.
#
# Only hand-written sources count. Generated XAML code-behind under obj/ and
# bin/ repeats every key the deleted page used to bind, so including it would
# keep a removed feature's keys alive forever and the scan would never fail.
$srcDir = Join-Path $Root 'src'
if (Test-Path -LiteralPath $srcDir) {
    $sources = Get-ChildItem -LiteralPath $srcDir -Recurse -File -Include '*.cs', '*.xaml' |
        Where-Object { $_.FullName -notmatch '[\\/]Locales[\\/]' } |
        Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' }
    if ($sources.Count -gt 0) {
        $corpus = ($sources | ForEach-Object { Get-Content -LiteralPath $_.FullName -Raw }) -join "`n"
        # Keys composed at runtime (for example "Suite_{slug}") are not written
        # literally anywhere, so the matching prefix in the source is the reference.
        $dynamicKeyPrefixes = @('Suite_')
        $dead = @($referenceKeys | Where-Object {
                $key = $_
                $dynamic = @($dynamicKeyPrefixes | Where-Object {
                        $key.StartsWith($_, [System.StringComparison]::Ordinal) -and
                        $corpus.Contains('"' + $_ + '{')
                    }).Count -gt 0
                -not $dynamic -and
                $corpus -notmatch ('"' + [regex]::Escape($key) + '"') -and
                $corpus -notmatch ('\[' + [regex]::Escape($key) + '\]')
            })
        if ($dead.Count -gt 0) {
            Write-Detail "$($dead.Count) catalog key(s) are not referenced by any source: $(Format-Sample $dead)"
            Add-Failure 'Dead keys' $dead.Count
        }
    }
    else {
        Write-Host "i18n:check: no .cs or .xaml file under src; the dead-key check would be vacuous."
        Add-Failure 'Guard coverage'
    }
}

# ---------------------------------------------------------------------------
# Hardcoded visible text in XAML.
# ---------------------------------------------------------------------------

# Every attribute that renders text to the user must read the catalog. A literal
# here ships the same words in all six languages, which is exactly the state the
# migration removed. Accessibility names count: they are what a screen reader
# announces, so a Spanish literal there is user-visible text.
$allowedLiterals = @(
    '^[^A-Za-zÀ-ÿ]*$',
    '^(CyberWall|CyberGems|Cyber|Wall|WFP|PID|INFO|US|Top \d+)$',
    '^©.*$',
    '^App Name$',
    '^C:\\.*$',
    '^(Wi-Fi / Ethernet|TCP • .*)$',
    '^[▲▼↓↑]?\s*\d+(\.\d+)?\s*(B|KB|MB|GB)(/s)?$',
    '^[↓↑▲]\s*\d+(\.\d+)?\s*B/s(\s+[↓↑]\s*\d+(\.\d+)?\s*B/s)?$',
    '^-?\d+s$',
    '^\d{1,2}:\d{2}$'
)
$literalPattern = '\b(Text|Content|Header|ToolTip|Caption|Watermark|AutomationProperties\.Name|AutomationProperties\.HelpText)="(?<value>[^"]*)"'

if (Test-Path -LiteralPath $srcDir) {
    $literals = @()
    $xamlFiles = @(Get-ChildItem -LiteralPath $srcDir -Recurse -File -Filter '*.xaml' |
            Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' })
    foreach ($file in $xamlFiles) {
        $text = Read-Utf8Text $file.FullName
        foreach ($match in [regex]::Matches($text, $literalPattern)) {
            $value = $match.Groups['value'].Value
            # A binding, a resource or an empty value carries no literal text.
            if (-not $value -or $value.StartsWith('{')) {
                continue
            }
            $trimmed = $value.Trim()
            $allowed = $false
            foreach ($rule in $allowedLiterals) {
                if ($trimmed -match $rule) {
                    $allowed = $true
                    break
                }
            }
            if (-not $allowed) {
                $literals += "$($file.Name): $($match.Groups[1].Value)=`"$value`""
            }
        }
    }

    if ($literals.Count -gt 0) {
        Write-Detail "$($literals.Count) hardcoded XAML literal(s): $(Format-Sample $literals)"
        Add-Failure 'Hardcoded XAML text' $literals.Count
    }
}

# ---------------------------------------------------------------------------
# Installer.
# ---------------------------------------------------------------------------

$installerText = Read-Utf8Text $installerPath
$languageBody = Get-SectionBody $installerText 'Languages'
$messageBody = Get-SectionBody $installerText 'CustomMessages'
$setupBody = Get-SectionBody $installerText 'Setup'

$installerLanguages = @()
foreach ($match in [regex]::Matches($languageBody, '(?m)^[ \t]*Name:\s*"(?<name>[^"]+)"\s*;\s*MessagesFile:\s*"(?<file>[^"]+)"')) {
    $installerLanguages += [pscustomobject]@{
        Name = $match.Groups['name'].Value
        File = $match.Groups['file'].Value
    }
}
$script:Checked.InstallerLanguages = $installerLanguages.Count

if ($installerLanguages.Count -eq 0) {
    Write-Host "i18n:check: CyberWall.iss declares no [Languages] entry; the installer check would be vacuous."
    Add-Failure 'Guard coverage'
}

$messages = @{}
foreach ($match in [regex]::Matches($messageBody, '(?m)^[ \t]*(?<lang>[A-Za-z0-9_]+)\.(?<key>[A-Za-z0-9_]+)[ \t]*=[ \t]*(?<value>.*)$')) {
    $languageName = $match.Groups['lang'].Value.ToLowerInvariant()
    $key = $match.Groups['key'].Value
    if (-not $messages.ContainsKey($languageName)) {
        $messages[$languageName] = @{}
    }
    $messages[$languageName][$key] = $match.Groups['value'].Value.Trim()
    $script:Checked.InstallerMessages = $script:Checked.InstallerMessages + 1
}

# Every registry language must be declared exactly once, with the same isl file.
foreach ($language in $languages) {
    if (-not $language.InnoName) {
        continue
    }
    $declared = @($installerLanguages | Where-Object { $_.Name -eq $language.InnoName })
    if ($declared.Count -eq 0) {
        Write-Detail "CyberWall.iss has no [Languages] entry named '$($language.InnoName)' ($($language.Code))."
        Add-Failure 'Installer language mismatch'
        continue
    }
    if ($declared.Count -gt 1) {
        Write-Detail "CyberWall.iss declares '$($language.InnoName)' $($declared.Count) times."
        Add-Failure 'Installer language mismatch' ($declared.Count - 1)
    }
    if ($declared[0].File -ne $language.InnoMessagesFile) {
        Write-Detail "'$($language.InnoName)' uses '$($declared[0].File)' instead of '$($language.InnoMessagesFile)'."
        Add-Failure 'Installer language mismatch'
    }

    $available = @()
    if ($messages.ContainsKey($language.InnoName)) {
        $available = $messages[$language.InnoName]
    }
    foreach ($key in $requiredMessages) {
        if (-not $available.ContainsKey($key) -or [string]::IsNullOrWhiteSpace($available[$key])) {
            Write-Detail "CyberWall.iss has no $($language.InnoName).$key message."
            Add-Failure 'Missing installer messages'
        }
    }
}

# A message can reach the user two ways: `{cm:Name}` in a section, or
# CustomMessage('Name') from the Pascal Script. Checking only the first form
# would report CloseBeforeUninstall as unused; it would also miss a message that
# is translated but never wired into the wizard.
$messageReferences = @()
foreach ($match in [regex]::Matches($installerText, '\{cm:([A-Za-z0-9_]+)')) {
    $messageReferences += $match.Groups[1].Value
}
foreach ($match in [regex]::Matches($installerText, "CustomMessage\(\s*'([A-Za-z0-9_]+)'")) {
    $messageReferences += $match.Groups[1].Value
}
$messageReferences = @($messageReferences | Sort-Object -Unique)
foreach ($key in $requiredMessages) {
    if ($messageReferences -notcontains $key) {
        Write-Detail "CyberWall.iss translates '$key' but never shows it: no {cm:$key} and no CustomMessage('$key')."
        Add-Failure 'Unreferenced installer messages'
    }
}

# No language outside the registry, and no message block for one.
foreach ($declared in $installerLanguages) {
    $known = @($languages | Where-Object { $_.InnoName -eq $declared.Name })
    if ($known.Count -eq 0) {
        Write-Detail "CyberWall.iss declares '$($declared.Name)', which the registry does not know."
        Add-Failure 'Installer language mismatch'
    }
}
foreach ($languageName in $messages.Keys) {
    $known = @($languages | Where-Object { $_.InnoName -eq $languageName })
    if ($known.Count -eq 0) {
        Write-Detail "CyberWall.iss has [CustomMessages] for '$languageName', which is not a declared language."
        Add-Failure 'Installer language mismatch'
    }
}

$dialogMatch = [regex]::Match($setupBody, '(?m)^[ \t]*ShowLanguageDialog[ \t]*=[ \t]*(?<value>\S+)')
if ($dialogMatch.Success -and $dialogMatch.Groups['value'].Value.Trim().ToLowerInvariant() -eq 'no') {
    Write-Detail 'ShowLanguageDialog=no hides the language selector on every install.'
    Add-Failure 'Language dialog suppressed'
}

# ---------------------------------------------------------------------------
# Result.
# ---------------------------------------------------------------------------

if ($script:Failures.Count -gt 0) {
    Print-Summary
    exit 1
}

Write-Host ("Localization: {0} languages, {1} catalogs, {2} keys, {3} installer languages, {4} installer messages; no problems found." -f `
    $script:Checked.Languages, $script:Checked.Catalogs, $script:Checked.Keys, `
    $script:Checked.InstallerLanguages, $script:Checked.InstallerMessages)
exit 0
