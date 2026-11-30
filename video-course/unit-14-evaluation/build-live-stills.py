"""Zoomed stills for the 27 Nov 2026 evaluation runs (Lab 14).

Sources are 3840x2160 screenshots of the two generated report.html pages, taken in a clean
Playwright browser during the recorded page walk (git-ignored:
production-batch/assets/evaluation-v2-stills). Crops and yellow frames are editorial; pixels are real.
"""
import sys
from pathlib import Path

UNIT = Path(__file__).resolve().parent
sys.path.insert(0, str(UNIT.parent / 'unit-13-hosting'))
import live_cards as lc  # noqa: E402

STILLS = lc.COURSE / 'production-batch/assets/evaluation-v2-stills'
ASSETS = UNIT / 'assets'
FULL = (0, 0, 3840, 2160)
BODY = (780, 439, 3060, 1721)


def still(name, crop, out, boxes=()):
    lc.zoom(STILLS / f'{name}.png', crop, ASSETS / out, boxes)


# Run 20261127T112542Z-fb1702: launcher, judge error
still('report-error-top', (0, 0, 2880, 1620), 'v2-error-banner.png', [(64, 64, 2800, 96)])
still('report-error-top', (0, 0, 2880, 1620), 'v2-error-row.png', [(1360, 630, 160, 68)])
still('report-error-row', (640, 560, 2560, 1440), 'v2-error-open.png', [(890, 884, 500, 56), (890, 1200, 780, 56)])
still('report-error-raw', (640, 880, 2275, 1280), 'v2-error-raw.png', [(805, 1284, 520, 56), (839, 1391, 233, 38)])

# Run 20261127T112736Z-2b976c: AAD-only wrapper, complete
still('report-final-top', (0, 150, 3200, 1800), 'v2-final-table-pass.png', [(60, 612, 2700, 380)])
still('report-final-top', (0, 150, 3200, 1800), 'v2-final-table-fail.png', [(60, 1002, 2700, 186)])
still('report-final-top', (0, 150, 3200, 1800), 'v2-final-judge-model.png', [(48, 326, 1784, 59)])
still('report-final-fo-base-checks', (780, 0, 3060, 1721), 'v2-base-checks.png', [(836, 2, 900, 52)])
still('report-final-fo-base-checks', (780, 0, 3060, 1721), 'v2-base-answer.png', [(872, 962, 2900, 112)])
still('report-final-fo-base-checks', (780, 0, 3060, 1721), 'v2-base-markdown.png')
still('report-final-fo-base-judge', BODY, 'v2-base-judge.png', [(836, 1684, 2930, 116)])
still('report-final-fo-base-raw-top', (780, 560, 2560, 1440), 'v2-base-raw.png', [(869, 1201, 339, 30), (930, 1337, 540, 109)])
still('report-final-fo-gov-open', BODY, 'v2-gov-evidence.png', [(866, 1757, 2800, 158)])
still('report-final-fo-gov-tools', BODY, 'v2-gov-tools.png', [(836, 1798, 1820, 56)])
still('report-final-fo-gov-tools', BODY, 'v2-gov-recommend.png', [(866, 1534, 2860, 111)])
print('Lab 14 live stills built')
