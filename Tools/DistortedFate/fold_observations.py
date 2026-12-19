"""Source-frame facts for the first spatial fold; no fitted Unity coordinates."""


def fold_observations(evidence_dir, boundary_review=None):
    # Frames were individually inspected with the adjoining frames and the
    # continuous sheets. The nine-frame spacing is a result, not a generator.
    rows = [
        (686, [686, 688], 'observed', 'screen-left planar advance', 'screen-up vertical growth', 'First sustained rise; f687 first visible new vertical length.'),
        (695, [695, 697], 'observed', 'screen-up vertical growth', 'short upper planar/depth arm', 'Rise reaches upper end; new short arm visible at f696.'),
        (704, [703, 710], 'observed-occluded-timing', 'short upper planar/depth arm', 'screen-left planar advance', 'Corner topology confirmed before/after flare; front cap partly hidden f705-709; representative frame remains an estimate.'),
        (713, [713, 715], 'observed', 'screen-left planar advance', 'screen-up vertical growth', 'Second rise begins f714 from the left end of the horizontal band.'),
        (722, [722, 724], 'observed', 'screen-up vertical growth', 'screen-left upper planar advance', 'Second rise reaches high white node; upper crossbar starts f723.'),
        (731, [731, 733], 'observed', 'screen-left upper planar advance', 'screen-left/down upper planar advance', 'Upper-frame elbow; rotating camera prevents identifying the world X/Z sign.'),
        (740, [740, 742], 'observed', 'screen-left/down upper planar advance', 'screen-right/down upper planar advance', 'Leftmost upper-frame elbow; completes the open upper C/U form.'),
        (749, [749, 751], 'observed', 'screen-right/down upper planar advance', 'screen-down vertical growth', 'Upper-frame right end turns down; sustained descending connector begins f750.'),
        (758, [758, 760], 'observed', 'screen-down vertical growth', 'screen-left lower planar advance', 'Descending connector ends; lower crossbar begins f759.'),
        (767, [767, 769], 'observed', 'screen-left lower planar advance', 'screen-up/left lower planar advance', 'Lower-frame corner follows the wireframe plane; screen-up motion here is not labelled a vertical rise.'),
        (776, [776, 778], 'observed', 'screen-up/left lower planar advance', 'screen-down vertical growth', 'Second sustained descent begins f777 at the upper-left white node.'),
        (785, [785, 787], 'observed', 'screen-down vertical growth', 'screen-right/up bottom planar advance', 'Second descent reaches the red-ring level; bottom planar arm starts f786.'),
        (794, [794, 796], 'observed', 'screen-right/up bottom planar advance', 'screen-right bottom planar advance', 'Bottom-frame elbow; tip advances to the right on f795-803.'),
        (803, [802, 811], 'observed-occluded-timing', 'screen-right bottom planar advance', 'screen-right/down; vertical-versus-depth unresolved', 'Flare hides the corner through f809; new right/down arm confirmed at f810-811. Exact transition and world axis are unresolved.'),
    ]
    events = []
    for i, (frame, frames, status, incoming, outgoing, basis) in enumerate(rows):
        events.append({
            'id': f'fold-{i + 1:02d}', 'sourceFrame': frame,
            'referenceTime': round(frame / 30, 6), 'sourceFrameRange': frames,
            'referenceTimeRange': [round(f / 30, 6) for f in (frames[0], frames[-1])],
            'evidenceStatus': status, 'incomingScreenDirection': incoming,
            'outgoingScreenDirection': outgoing, 'basis': basis,
            'evidenceSheet': f'fold-turncheck{1 + i // 4}.jpg',
            'inputMechanism': 'Visible direction change; source video does not distinguish user click from a scene trigger.',
        })
    return {
        'levelId': 'BV1o4sB6vE77', 'timeDomain': 'reference-audio',
        'referenceOffsetSec': 0, 'fps': 30, 'zeroBasedFrames': True,
        'evidenceDirectory': str(evidence_dir),
        'stageAEvidence': '/tmp/opencode/df-stageA-20261204/fold-sequence/manifest.json',
        'coordinateMeaning': 'Screen directions and persistent layer connections under a rotating camera. World X/Z signs and scale require scene fitting; Y=0 cannot express the observed structure.',
        'continuousReview': {'startFrame': 675, 'endFrame': 812, 'samplingFps': 30,
            'sheets': ['fold-before.jpg', 'fold-prelude.jpg', 'fold-entry1.jpg', 'fold-entry2.jpg', 'fold-entry3.jpg', 'fold-down1.jpg', 'fold-down2.jpg', 'fold-down3.jpg', 'fold-end.jpg']},
        'foldBoundaries': {'entryCornerFrameRange': [686, 687],
            'firstVisibleVerticalGrowthFrame': 687, 'firstVisibleVerticalGrowthTime': 22.9,
            'lastVisibleRouteFrame': 812, 'lastVisibleRouteTime': 27.066667,
            'glitchOverlayStartsFrame': 812, 'glitchOverlayStartsTime': 27.066667,
            'glitchOverlayMeaning': 'First horizontal blue noise bands; isolated rectangular artifacts already exist at f811.',
            'routeTrackingOccludedFromFrame': 813, 'routeTrackingOccludedFromTime': 27.1,
            'occlusionStartsFrame': 813, 'occlusionStartsTime': 27.1,
            'occlusionMeaning': 'Route-tracking occlusion, not the start of the horizontal glitch overlay.',
            'boundaryReview': boundary_review,
            'exitMeaning': 'End of visible observation, not a confirmed return to flat ground or a measured next turn.'},
        'events': events,
        'verticalConnections': [
            {'entryEvent': 'fold-01', 'exitEvent': 'fold-02', 'firstGrowthFrame': 687, 'arrivalFrame': 695, 'screenDirection': 'up', 'sourceTimeRange': [22.9, 23.166667]},
            {'entryEvent': 'fold-04', 'exitEvent': 'fold-05', 'firstGrowthFrame': 714, 'arrivalFrame': 722, 'screenDirection': 'up', 'sourceTimeRange': [23.8, 24.066667]},
            {'entryEvent': 'fold-08', 'exitEvent': 'fold-09', 'firstGrowthFrame': 750, 'arrivalFrame': 758, 'screenDirection': 'down', 'sourceTimeRange': [25.0, 25.266667]},
            {'entryEvent': 'fold-11', 'exitEvent': 'fold-12', 'firstGrowthFrame': 777, 'arrivalFrame': 785, 'screenDirection': 'down', 'sourceTimeRange': [25.9, 26.166667]},
        ],
        'integration': {
            'owner': 'Epicurus/Core',
            'requirements': [
                'Configure native XYZ direction pairs and supporting route geometry at the listed corners; maintain layer connectivity.',
                'ChangeDirection.firstDirection/secondDirection are Euler-angle vectors, not translation vectors. ChangeType.Turn invokes the existing Player.Turn.',
                'GravityTrigger is available if required by native grounding; the video alone does not specify a gravity vector.',
                'Sustained straight vertical connectors are observed; no ballistic jump trajectory was measured.',
                'Map each measured direction-change event to the native input/trigger contract; avoid applying both a click and an automatic Turn for the same corner.',
            ],
            'unresolved': ['World-coordinate basis, direction signs and unit scale', 'Exact timing at f704 and f803 under flare', 'World axis of the final f804-812 arm', 'Route continuation behind glitch after f813'],
        },
    }
