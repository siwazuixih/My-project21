"""Action-scoped contact configuration. No IO or device ownership here."""
import math
from compliance_profile import load_profile


def number(settings, name, low, high):
    value = settings[name]
    if isinstance(value, bool) or not isinstance(value, (int, float)) or not math.isfinite(value) or not low <= value <= high:
        raise ValueError('Invalid {}: {} (required {}..{})'.format(name, value, low, high))
    return value


def budget(settings, insert):
    distance_name = 'insertionMm' if insert else 'withdrawalMm'
    timeout_name = 'contactStageTimeoutSeconds' if insert else 'exitStageTimeoutSeconds'
    distance = number(settings, distance_name, 0, 100)
    configured = number(settings, timeout_name, 0, 600)
    speed = min(.4 if insert else .6, number(settings, 'contactSpeedMmS', .1, 5))
    step = min(.10 if insert else .15, number(settings, 'contactStepMm', .001, 5), speed * .25)
    theoretical = distance / speed
    if configured:
        if configured <= theoretical:
            raise ValueError('V4 {} budget: {}mm at <={}mm/s requires >{:.1f}s; {}={}s. No motion dispatched; use 0 for automatic planning.'.format(
                'insertion' if insert else 'exit', distance, speed, theoretical, timeout_name, configured))
        return configured
    # Match FieldCommissioningSettings; .35s/segment is an estimate informed by field logs.
    suggested = math.ceil(theoretical + math.ceil(distance / step) * .35 + 20 + 10)
    if suggested > 600:
        raise ValueError('Automatic {}={}s exceeds 600s; review distance/parameters'.format(timeout_name, suggested))
    return suggested


def resolve(settings, workflow):
    if workflow not in ('full', 'insert', 'withdraw', 'unload'):
        raise ValueError('Invalid cycle workflow')
    s = dict(settings)
    tool = number(s, 'toolNumber', 0, 50)
    if tool != int(tool):
        raise ValueError('toolNumber must be integer')
    number(s, 'contactSpeedMmS', .1, 5)
    number(s, 'contactStepMm', .001, 5)
    force = number(s, 'forceLimitN', .1, 30)
    number(s, 'momentLimitNm', .1, 10)
    number(s, 'lateralLimitN', .1, force)
    trigger = number(s, 'contactLateralTrigger', .01, 30)
    clear = number(s, 'contactLateralClear', .001, trigger)
    if clear >= trigger:
        raise ValueError('Require lateral clear < trigger')
    if workflow in ('full', 'insert'):
        s['contactStageTimeoutSeconds'] = budget(s, True)
    if workflow in ('full', 'withdraw'):
        s['exitStageTimeoutSeconds'] = budget(s, False)
    if workflow == 'full':
        number(s, 'tightenTimeoutSeconds', 1, 300)
        number(s, 'beforeTightenSeconds', 0, 60)
        number(s, 'beforeExitSeconds', 0, 60)
    # Freeze only selected profiles before a thread/lease/contact record is created.
    stages = ('insert', 'exit') if workflow == 'full' else ('insert',) if workflow == 'insert' else ('exit',)
    s['_profiles'] = {stage: load_profile(stage) for stage in stages}
    if any(p['rotation']['enabled'] for p in s['_profiles'].values()):
        raise ValueError('Unity V4 translation recovery is active; optional tilt has not been commissioned')
    return s
