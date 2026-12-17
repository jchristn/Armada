from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.check_run_type_enum import CheckRunTypeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="WorkflowProfileCommandPreview")

_WIRE_NAMES = camel_names(
    "CheckType",
    "Command",
    "EnvironmentName",
)


@_attrs_define
class WorkflowProfileCommandPreview:
    """
    Attributes:
        check_type (CheckRunTypeEnum):
        command (str):
        environment_name (None | str | Unset):
    """

    check_type: CheckRunTypeEnum
    command: str
    environment_name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        check_type = self.check_type.value

        command = self.command

        environment_name: None | str | Unset
        if isinstance(self.environment_name, Unset):
            environment_name = UNSET
        else:
            environment_name = self.environment_name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CheckType": check_type,
                "Command": command,
            }
        )
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        check_type = CheckRunTypeEnum(d.pop("CheckType"))

        command = d.pop("Command")

        def _parse_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_name = _parse_environment_name(d.pop("EnvironmentName", UNSET))

        workflow_profile_command_preview = cls(
            check_type=check_type,
            command=command,
            environment_name=environment_name,
        )

        workflow_profile_command_preview.additional_properties = d
        return workflow_profile_command_preview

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
