from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.release_stage_enum import ReleaseStageEnum
from ..wire import camel_names

T = TypeVar("T", bound="ReleaseCommandPreview")

_WIRE_NAMES = camel_names(
    "Stage",
    "Label",
    "Command",
)


@_attrs_define
class ReleaseCommandPreview:
    """
    Attributes:
        stage (ReleaseStageEnum):
        label (str):
        command (str):
    """

    stage: ReleaseStageEnum
    label: str
    command: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        stage = self.stage.value

        label = self.label

        command = self.command

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Stage": stage,
                "Label": label,
                "Command": command,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        stage = ReleaseStageEnum(d.pop("Stage"))

        label = d.pop("Label")

        command = d.pop("Command")

        release_command_preview = cls(
            stage=stage,
            label=label,
            command=command,
        )

        release_command_preview.additional_properties = d
        return release_command_preview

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
