# Consume the output of --seat-guild-years. Keep the 24 annual observations
# and verify all four governments against their four-year closing reports.
[CmdletBinding()]
param(
    [Parameter(Mandatory,ValueFromPipeline)][string]$Line
)
begin {
    $ErrorActionPreference = 'Stop'
    $observed = @{}
    $countries = @{}
    $seeds = @(17201,17205,17208,17211,17214,17200)
    $finished = $false
}
process {
    if ($Line -match '^(Fleet|Guild|Fashion|Merchant)\|') {
        $parts = $Line.Split('|')
        $key = $parts[0] + '/' + $parts[1] + '/' + $parts[2]
        $size = switch ($parts[0]) { 'Fleet' {12} 'Fashion' {17} 'Merchant' {12} 'Guild' {22} }
        if ($parts.Count -ne $size -or $observed.ContainsKey($key)) { throw "Bad observation $key" }
        $observed[$key] = $parts
    } elseif ($Line -match '^\d+,') {
        $parts = $Line.Split(',')
        $key = $parts[0] + '/' + $parts[2]
        if ($parts.Count -ne 14 -or $countries.ContainsKey($key) -or [int]$parts[0] -notin (191..210) -or
            [int]$parts[2] -notin $seeds -or [int]$parts[2] -ne (17200 + [int]$parts[1]) -or
            [bool]::Parse($parts[3]) -ne ([int]$parts[1] -in 1,8,14)) { throw "Bad country report $key" }
        $countries[$key] = $parts
    } elseif ($Line -like 'Court campaigns*120 starts,*16 reloads per country.') {
        $finished = $true
    }
}
end {
    if (!$finished -or $observed.Count -ne 96 -or $countries.Count -ne 120) { throw 'Incomplete four-year run' }
    $results = foreach ($seed in $seeds) {
        $last = $null
        foreach ($day in 24,48,72,96) {
            $guild = $observed["Guild/$seed/$day"]
            $fleet = $observed["Fleet/$seed/$day"]
            $shop = $observed["Fashion/$seed/$day"]
            $merchant = $observed["Merchant/$seed/$day"]
            if (!$guild -or !$fleet -or !$shop -or !$merchant) { throw "Missing review $seed/$day" }
            $row = [pscustomobject]@{
                Seed=$seed
                StartAge=$seed-17200
                Day=$day
                Accepted=[int]$guild[3]
                Rejected=[int]$guild[4]
                GuildPayShortfalls=[int]$guild[8]
                GuildCrisisDays=[int]$guild[9]
                GuildHonours=[int]$guild[15]
                Generation=[int]$fleet[3]
                Proven=[int]$fleet[4]
                Civilian=[int]$fleet[5]
                Army=[int]$fleet[6]
                MarketCircuits=[int]$fleet[7]
                Serviced=[int]$fleet[8]
                Lapsed=[int]$fleet[9]
                FleetPayShortfalls=[int]$fleet[10]
                FleetHonours=[int]$fleet[11]
                Woven=[int]$shop[3]
                Cut=[int]$shop[4]
                Sold=[int]$shop[5]
                Donated=[int]$shop[6]
                WrittenOff=[int]$shop[7]
                Discarded=[int]$shop[8]
                Rack=[int]$shop[9]
                Packed=[int]$shop[10]
                Launches=[int]$shop[11]
                Seasons=[int]$shop[12]
                Receipts=[int]$shop[13]
                ShopPayShortfalls=[int]$shop[14]
                ShopMealShortfalls=[int]$shop[15]
                ShopHonours=[int]$shop[16]
                Fairs=[int]$merchant[3]
                CompletedFairs=[int]$merchant[4]
                BundlesSold=[int]$merchant[5]
                BundlesLost=[int]$merchant[6]
                Journeys=[int]$merchant[7]
                CommerceVotes=[int]$merchant[8]
                RegionalVotes=[int]$merchant[9]
                Charters=[int]$merchant[10]
                MerchantHonours=[int]$merchant[11]
            }
            foreach ($field in $row.PSObject.Properties.Name) {
                if ($row.$field -lt 0 -or ($last -and $field -ne 'Rack' -and $last.$field -gt $row.$field)) { throw "Counter decreased $seed/$day/$field" }
            }
            $transit = 2 * $row.Fairs - $row.BundlesSold - $row.BundlesLost
            if ($transit -notin 0,1,2 -or $row.CompletedFairs -gt $row.Fairs -or $row.CompletedFairs -gt $row.Journeys -or
                $row.BundlesSold -lt (2 * $row.CompletedFairs) -or
                ($row.CommerceVotes + $row.RegionalVotes + 2 * $row.Charters) -gt $row.Journeys -or
                ($row.MerchantHonours -gt 0) -ne ($row.CommerceVotes -gt 0 -and $row.RegionalVotes -gt 0)) {
                throw "Invalid merchant ledger $seed/$day"
            }
            $packed = $row.Packed - $row.Launches
            if ($row.Rack -gt 12 -or $packed -notin 0,1 -or ($row.Woven % 2) -or ($row.Cut % 2) -or
                ($row.Rack + 2 * $packed) -gt 12 -or $row.Cut -ne ($row.Sold + $row.Donated + $row.WrittenOff + $row.Discarded + $row.Rack + 2 * $packed) -or
                $row.Receipts -lt $row.Sold -or $row.Receipts -gt (5 * $row.Sold) -or
                $row.Seasons -gt 15 -or ($last -and ($last.Seasons -band $row.Seasons) -ne $last.Seasons) -or
                $row.ShopPayShortfalls -gt $day -or $row.ShopMealShortfalls -gt $day -or
                ($row.ShopHonours -gt 0) -ne ($row.Seasons -eq 15)) { throw "Invalid clothing ledger $seed/$day" }
            if ($row.Proven -gt $row.Generation -or $row.Generation -gt ($row.Proven + 1) -or
                $row.MarketCircuits -gt $row.Civilian -or $row.Serviced -gt ($row.Civilian + $row.Army) -or
                $row.GuildPayShortfalls -gt $day -or $row.FleetPayShortfalls -gt $day -or
                ($row.GuildHonours -gt 0) -ne ($row.Accepted -ge 3) -or
                ($row.FleetHonours -gt 0) -ne ($row.Civilian -ge 2 -and $row.Army -ge 2 -and $row.Generation -ge 3)) {
                throw "Invalid ledger or honour $seed/$day"
            }
            $row
            $last = $row
        }
        $g = $countries["191/$seed"]
        $f = $countries["192/$seed"]
        $s = $countries["193/$seed"]
        if ($last.MerchantHonours -ne [int]$countries["194/$seed"][11]) { throw "Merchant honour mismatch $seed" }
        if ($last.ShopPayShortfalls -ne [int]$s[7] -or $last.ShopMealShortfalls -ne [int]$s[8] -or
            $last.ShopHonours -ne [int]$s[11] -or $last.GuildPayShortfalls -ne [int]$g[7] -or $last.GuildCrisisDays -ne [int]$g[9] -or
            $last.GuildHonours -ne [int]$g[11] -or $last.FleetPayShortfalls -ne [int]$f[7] -or
            $last.FleetHonours -ne [int]$f[11]) { throw "Closing report mismatch $seed" }
    }
    $results
}
