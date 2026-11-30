"""One-off edit of 27 Nov 2026: bring lab.md in line with the evaluation runs shown in the video."""
from pathlib import Path

UNIT = Path(__file__).resolve().parent
lines = (UNIT / 'lab.md').read_text(encoding='utf-8').split('\n')


def index(prefix):
    return next(i for i, line in enumerate(lines) if line.startswith(prefix))


lines[index('Fresh run `20261125T044722Z-5fd3b0`')] = (
    'The video shows two runs made on 27 November 2026. Run `20261127T112542Z-fb1702` (the launcher, both cases '
    'requested) stopped after its first arm with ERROR. Run `20261127T112736Z-2b976c` (the AAD-only wrapper below) '
    'completed: current-state PASS in baseline and governed; forgotten-override FAIL in baseline and PASS in governed, '
    'in 166 seconds. Only these two cases, once per arm, were measured. An earlier complete run, '
    '`20261125T044722Z-5fd3b0`, gave the same four results; it is no longer shown. Local artifacts per run: '
    '`evaluation/assert_demo/artifacts/<run-id>/report.html`, `summary.json`, `manifest.json`, and per-case '
    'logs/observations. Keep original artifacts; do not edit scores.')
lines[index('Two earlier attempts reported ERROR')] = (
    'The launcher run reported ERROR because the judge received mutually exclusive authentication inputs. The report '
    'shows the symptom, not the cause: expand the row, then "Raw scores and observations", and `"scores": []` is empty '
    'although the execution checks passed and `get_streetlight_state` completed. The cause is in the run log '
    '(`artifacts/20261127T112542Z-fb1702/current-state/baseline.log`: `api_key`, `azure_ad_token` and '
    '`azure_ad_token_provider` arguments are mutually exclusive), which the video prints in the terminal with '
    '`Get-Content … -Tail 16`. In that terminal the judge endpoint, API version and `ASSERT_AZURE_USE_AAD=1` were set '
    'off screen and the key variables were removed from the process, and the launcher still failed; the wrapper, '
    'which also disables automatic `.env` loading, succeeded. Where the extra key comes from was not traced further. '
    'A missing judge score did not become a PASS. No agent or requirement change was made between the two runs. '
    'Do not print credentials or modify shared cloud settings to troubleshoot this. The same error occurred in two '
    'attempts on 25 November.')
(UNIT / 'lab.md').write_text('\n'.join(lines), encoding='utf-8')
print('lab.md updated')
