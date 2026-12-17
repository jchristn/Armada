from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="StageOutcomeReclassifyResult")

_WIRE_NAMES = camel_names(
    "Examined",
    "Changed",
    "SkippedManual",
)


@_attrs_define
class StageOutcomeReclassifyResult:
    """
    Attributes:
        examined (int):
        changed (int):
        skipped_manual (int):
    """

    examined: int
    changed: int
    skipped_manual: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        examined = self.examined

        changed = self.changed

        skipped_manual = self.skipped_manual

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Examined": examined,
                "Changed": changed,
                "SkippedManual": skipped_manual,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        examined = d.pop("Examined")

        changed = d.pop("Changed")

        skipped_manual = d.pop("SkippedManual")

        stage_outcome_reclassify_result = cls(
            examined=examined,
            changed=changed,
            skipped_manual=skipped_manual,
        )

        stage_outcome_reclassify_result.additional_properties = d
        return stage_outcome_reclassify_result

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
