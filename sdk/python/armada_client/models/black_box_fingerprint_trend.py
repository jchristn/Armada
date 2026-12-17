from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_phase_enum import BlackBoxPhaseEnum
from ..models.black_box_step_enum import BlackBoxStepEnum
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_version_count import BlackBoxVersionCount


T = TypeVar("T", bound="BlackBoxFingerprintTrend")

_WIRE_NAMES = camel_names(
    "Fingerprint",
    "Phase",
    "Step",
    "Total",
    "Truncated",
    "Versions",
)


@_attrs_define
class BlackBoxFingerprintTrend:
    """
    Attributes:
        fingerprint (str):
        phase (BlackBoxPhaseEnum):
        step (BlackBoxStepEnum):
        total (int):
        truncated (bool):
        versions (list[BlackBoxVersionCount]):
    """

    fingerprint: str
    phase: BlackBoxPhaseEnum
    step: BlackBoxStepEnum
    total: int
    truncated: bool
    versions: list[BlackBoxVersionCount]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        fingerprint = self.fingerprint

        phase = self.phase.value

        step = self.step.value

        total = self.total

        truncated = self.truncated

        versions = []
        for versions_item_data in self.versions:
            versions_item = versions_item_data.to_dict()
            versions.append(versions_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Fingerprint": fingerprint,
                "Phase": phase,
                "Step": step,
                "Total": total,
                "Truncated": truncated,
                "Versions": versions,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_version_count import BlackBoxVersionCount  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        fingerprint = d.pop("Fingerprint")

        phase = BlackBoxPhaseEnum(d.pop("Phase"))

        step = BlackBoxStepEnum(d.pop("Step"))

        total = d.pop("Total")

        truncated = d.pop("Truncated")

        versions = []
        _versions = d.pop("Versions")
        for versions_item_data in _versions:
            versions_item = BlackBoxVersionCount.from_dict(versions_item_data)

            versions.append(versions_item)

        black_box_fingerprint_trend = cls(
            fingerprint=fingerprint,
            phase=phase,
            step=step,
            total=total,
            truncated=truncated,
            versions=versions,
        )

        black_box_fingerprint_trend.additional_properties = d
        return black_box_fingerprint_trend

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
