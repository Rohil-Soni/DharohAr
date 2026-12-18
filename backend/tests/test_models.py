import copy

import pytest
from pydantic import ValidationError

from app.models import SiteManifest


def test_bundled_temple1_is_valid(temple1):
    m = SiteManifest.model_validate(temple1)
    assert m.id == "temple1"
    assert len(m.model.eras[0].chunks) == 7
    assert m.languages() == ["en", "hi"]


@pytest.mark.parametrize("mutate", [
    lambda m: m.update(id="Bad Id"),
    lambda m: m["model"].update(defaultEra="nope"),
    lambda m: m["model"]["eras"][0]["chunks"][0].update(path="../../etc/passwd"),
    lambda m: m["model"]["eras"][0]["chunks"][0].update(path="/abs.glb"),
    lambda m: m["model"]["eras"][0]["chunks"].append(dict(m["model"]["eras"][0]["chunks"][0])),
    lambda m: m["trails"][0]["poiIds"].append("missing"),
    lambda m: m["pois"][0]["quiz"][0].update(answerIndex=9),
    lambda m: m["pois"][0].update(modelPosition=[1, 2]),
    lambda m: m["location"].update(lat=123),
])
def test_invalid_manifests_are_rejected(temple1, mutate):
    m = copy.deepcopy(temple1)
    mutate(m)
    with pytest.raises(ValidationError):
        SiteManifest.model_validate(m)
