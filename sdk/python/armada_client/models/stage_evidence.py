from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="StageEvidence")

_WIRE_NAMES = camel_names(
    "checksRun",
    "inspectedFiles",
)


@_attrs_define
class StageEvidence:
    """
    Attributes:
        checks_run (list[str]):
        inspected_files (list[str]):
    """

    checks_run: list[str]
    inspected_files: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        checks_run = self.checks_run

        inspected_files = self.inspected_files

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "checksRun": checks_run,
                "inspectedFiles": inspected_files,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        checks_run = cast(list[str], d.pop("checksRun"))

        inspected_files = cast(list[str], d.pop("inspectedFiles"))

        stage_evidence = cls(
            checks_run=checks_run,
            inspected_files=inspected_files,
        )

        stage_evidence.additional_properties = d
        return stage_evidence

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
