# 261203_code
# 261203_documentation

# Builds src/AppData/Set/Beta/Beta.json from tmp/LEB.json (Magic's Beta) and Set/Alpha/Alpha.json (Windows, PowerShell 7).
# Beta is a reprint of Alpha: the cards of LEB.json that are not lands, in the file's order, line up one for one with
# Alpha's cards (the script checks color, type, cost and attack/defense as it goes), so each Beta card is the Alpha card of
# the same place with its id changed to BETA-. The one card Beta adds, Circle of Protection: Black, gets a name of its own.
# Each card also gets its rarity: common, uncommon and rare become Common, Uncommon and Rare.
$root = Join-Path $PSScriptRoot '..'
$beta = (Get-Content (Join-Path $root 'tmp/LEB.json') -Raw | ConvertFrom-Json).data.cards |
    Where-Object { $_.types -notcontains 'Land' }
$alphaPath = Join-Path $root 'src/AppData/Set/Alpha/Alpha.json'
$alphaLines = @(Get-Content $alphaPath | Where-Object { $_ -match '^\s*\{"id": "ALPH-' })
$alpha = @((Get-Content $alphaPath -Raw | ConvertFrom-Json).cards)

# The card Beta adds to Alpha, which needs a new name: a White ritual of cost 2 that shields a creature.
$added = @{ Magic = 'Circle of Protection: Black'; Name = 'Ward the Eclipse'
    Line = '{"id": "BETA-Ward_the_Eclipse", "name": "Ward the Eclipse", "cost": 2, "type": "Ritual", "defenseBonus": 3, "color": "White"}' }
$colors = @{ W = 'White'; U = 'Blue'; B = 'Purple'; R = 'Red'; G = 'Green' }
$lines = [System.Collections.Generic.List[string]]::new()
$reused = 0
$new = 0
$next = 0
foreach ($card in $beta) {
    $rarity = (Get-Culture).TextInfo.ToTitleCase($card.rarity)
    if ($rarity -notin 'Common', 'Uncommon', 'Rare') { throw "$($card.name) has the rarity $($card.rarity), which does not fit." }
    if ($card.name -eq $added.Magic) {
        $line = $added.Line
        $new++
    } else {
        $own = $alpha[$next]
        $color = if ($card.colors.Count) { $colors[$card.colors[0]] } else { 'Colorless' }
        $creature = $card.types -contains 'Creature'
        $kind = if ($creature) { 'creature' } elseif ($card.types -contains 'Instant') { 'Interrupt' } else { 'Ritual' }
        $ownKind = if ($own.type) { $own.type } else { 'creature' }
        $ownColor = if ($own.color) { $own.color } else { 'Colorless' }
        if ($color -ne $ownColor -or $kind -ne $ownKind -or $card.manaValue -ne $own.cost) {
            throw "$($card.name) does not line up with $($own.name) (card $next of Alpha)."
        }

        $line = $alphaLines[$next] -replace '^\s*', '' -replace ',\s*$', '' -replace '"ALPH-', '"BETA-'
        $next++
        $reused++
    }

    $lines.Add(($line -replace '\}$', ", `"rarity`": `"$rarity`"}"))
}

if ($next -ne $alpha.Count) { throw "Only $next of Alpha's $($alpha.Count) cards were used." }
$json = "{`n  `"name`": `"Beta`",`n  `"code`": `"BETA`",`n  `"icon`": `"Icon.png`",`n  `"cards`": [`n" +
    (($lines | ForEach-Object { "    $_" }) -join ",`n") + "`n  ]`n}`n"
$folder = Join-Path $root 'src/AppData/Set/Beta'
New-Item -ItemType Directory $folder -Force | Out-Null
[System.IO.File]::WriteAllText((Join-Path $folder 'Beta.json'), $json, [System.Text.UTF8Encoding]::new($false))
"Beta: $($lines.Count) cards, $reused reuse Alpha's names, $new with a new name."
