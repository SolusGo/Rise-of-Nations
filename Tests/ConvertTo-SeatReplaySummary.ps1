# Keep comparable timings after the isolated replay has deleted its scratch files.
# Pass the object returned by Measure-SeatReplay.ps1 through the pipeline.
[CmdletBinding()]
param(
    [Parameter(Mandatory,ValueFromPipeline)][psobject]$Report,
    [Parameter(Mandatory)][ValidateSet('campaign','battle')][string]$Trial,
    [ValidateRange(1,100)][int]$Run=1
)
process {
    $r=$Report
    $scene=$r.sceneCpu.sceneIntervals
    $inputTimes=$r.firstEventToCommit
    $battle=$Trial -eq 'battle'
    if ($r.mode -ne 'headless scene CPU, no display' -or !$r.version -or $r.measuredSpeed -le 0 -or
        $r.simTicks -lt $(if($battle){320}else{960}) -or $scene.samples -lt 1 -or
        $inputTimes.samples -lt 1 -or $r.queuedOnArrival.samples+$r.readyOnArrival.samples -ne $inputTimes.samples -or
        $r.dawnKeyToReceipt.samples -lt 1 -or $r.dawnKeyToReceipt.samples -ne $r.dawnKeyToNextFrameAfterAction.samples -or
        ($battle -and ($r.sceneCpu.selected -ne 300 -or $r.sceneCpu.peakVisible -lt 5000)) -or
        (!$battle -and $r.dayWork.samples -lt 1)) {
        throw "Incomplete headless $Trial sample for run $Run"
    }
    [pscustomobject][ordered]@{
        Build=$r.version; Trial=$Trial; Run=$Run; Ticks=$r.simTicks; Speed=$r.measuredSpeed
        MotionInterval=$r.motionInterval; Inputs=$inputTimes.samples; InputP95ms=$inputTimes.p95Ms
        InputP99ms=$inputTimes.p99Ms; WorstInputMs=$inputTimes.worstMs; InputsOver33ms=$inputTimes.above33
        Queued=$r.queuedOnArrival.samples; QueuedOver33ms=$r.queuedOnArrival.above33
        QueuedP95ms=if($r.queuedOnArrival.samples){$r.queuedOnArrival.p95Ms}
        ReadyP95ms=if($r.readyOnArrival.samples){$r.readyOnArrival.p95Ms}
        Slices=$r.simulationSlices.samples; SliceP95ms=$r.simulationSlices.p95Ms; WorstSliceMs=$r.simulationSlices.worstMs
        InputMedianMs=$inputTimes.medianMs
        TickMedianMs=$r.tickWork.medianMs; TickP95ms=$r.tickWork.p95Ms; TickP99ms=$r.tickWork.p99Ms
        WorstTickMs=$r.tickWork.worstMs; SceneMedianMs=$scene.medianMs
        Intervals=$scene.samples; SceneP95ms=$scene.p95Ms; SceneP99ms=$scene.p99Ms
        WorstIntervalMs=$scene.worstMs; IntervalsOver33ms=$scene.above33; IntervalsOver200ms=$scene.above200
        # Phase peaks include initialisation. Keep the later scene maximum separately.
        FirstSceneMs=$r.sceneCpu.firstSceneMs
        WorstSubsequentSceneMs=$r.sceneCpu.subsequent.worstMs
        WorstBuildingsMs=$r.sceneCpu.phases.Buildings.WorstMs
        WorstTerrainMs=$r.sceneCpu.phases.Terrain.WorstMs
        WorstCitizensMs=$r.sceneCpu.phases.Citizens.WorstMs
        RequestedSpeed=if($r.requestedSpeed){$r.requestedSpeed}else{1}
        FinalState=$r.finalState
        DayChanges=$r.dayWork.samples
        MedianDayMs=if($r.dayWork.samples){$r.dayWork.medianMs}
        WorstDayMs=if($r.dayWork.samples){$r.dayWork.worstMs}
        InFrameDawnKeys=if([version]$r.version -ge [version]'0.17.22'){$r.inFrameKeys}else{0}
        DawnKeys=$r.dawnKeyToReceipt.samples; DawnReceiptP95ms=$r.dawnKeyToReceipt.p95Ms
        DawnNextFrameP95ms=$r.dawnKeyToNextFrameAfterAction.p95Ms
        HeldRankFrames=$r.sceneCpu.heldRankFrames
    }
}
