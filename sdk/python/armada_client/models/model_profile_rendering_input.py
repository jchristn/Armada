from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelProfileRenderingInput")

_WIRE_NAMES = camel_names(
    "Template",
    "RepeatContractAtEnd",
    "MaxFilesPerMission",
)


@_attrs_define
class ModelProfileRenderingInput:
    """
    Attributes:
        template (None | str | Unset):
        repeat_contract_at_end (bool | None | Unset):
        max_files_per_mission (int | None | Unset):
    """

    template: None | str | Unset = UNSET
    repeat_contract_at_end: bool | None | Unset = UNSET
    max_files_per_mission: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        template: None | str | Unset
        if isinstance(self.template, Unset):
            template = UNSET
        else:
            template = self.template

        repeat_contract_at_end: bool | None | Unset
        if isinstance(self.repeat_contract_at_end, Unset):
            repeat_contract_at_end = UNSET
        else:
            repeat_contract_at_end = self.repeat_contract_at_end

        max_files_per_mission: int | None | Unset
        if isinstance(self.max_files_per_mission, Unset):
            max_files_per_mission = UNSET
        else:
            max_files_per_mission = self.max_files_per_mission

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if template is not UNSET:
            field_dict["Template"] = template
        if repeat_contract_at_end is not UNSET:
            field_dict["RepeatContractAtEnd"] = repeat_contract_at_end
        if max_files_per_mission is not UNSET:
            field_dict["MaxFilesPerMission"] = max_files_per_mission

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_template(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        template = _parse_template(d.pop("Template", UNSET))

        def _parse_repeat_contract_at_end(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        repeat_contract_at_end = _parse_repeat_contract_at_end(d.pop("RepeatContractAtEnd", UNSET))

        def _parse_max_files_per_mission(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_files_per_mission = _parse_max_files_per_mission(d.pop("MaxFilesPerMission", UNSET))

        model_profile_rendering_input = cls(
            template=template,
            repeat_contract_at_end=repeat_contract_at_end,
            max_files_per_mission=max_files_per_mission,
        )

        model_profile_rendering_input.additional_properties = d
        return model_profile_rendering_input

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
