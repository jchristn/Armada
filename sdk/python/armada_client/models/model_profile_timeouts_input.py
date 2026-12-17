from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelProfileTimeoutsInput")

_WIRE_NAMES = camel_names(
    "StallThresholdMinutes",
    "ToolWaitHardLimitMinutes",
    "MaxRuntimeMinutes",
    "FirstOutputMinutes",
)


@_attrs_define
class ModelProfileTimeoutsInput:
    """
    Attributes:
        stall_threshold_minutes (int | None | Unset):
        tool_wait_hard_limit_minutes (int | None | Unset):
        max_runtime_minutes (int | None | Unset):
        first_output_minutes (int | None | Unset):
    """

    stall_threshold_minutes: int | None | Unset = UNSET
    tool_wait_hard_limit_minutes: int | None | Unset = UNSET
    max_runtime_minutes: int | None | Unset = UNSET
    first_output_minutes: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        stall_threshold_minutes: int | None | Unset
        if isinstance(self.stall_threshold_minutes, Unset):
            stall_threshold_minutes = UNSET
        else:
            stall_threshold_minutes = self.stall_threshold_minutes

        tool_wait_hard_limit_minutes: int | None | Unset
        if isinstance(self.tool_wait_hard_limit_minutes, Unset):
            tool_wait_hard_limit_minutes = UNSET
        else:
            tool_wait_hard_limit_minutes = self.tool_wait_hard_limit_minutes

        max_runtime_minutes: int | None | Unset
        if isinstance(self.max_runtime_minutes, Unset):
            max_runtime_minutes = UNSET
        else:
            max_runtime_minutes = self.max_runtime_minutes

        first_output_minutes: int | None | Unset
        if isinstance(self.first_output_minutes, Unset):
            first_output_minutes = UNSET
        else:
            first_output_minutes = self.first_output_minutes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if stall_threshold_minutes is not UNSET:
            field_dict["StallThresholdMinutes"] = stall_threshold_minutes
        if tool_wait_hard_limit_minutes is not UNSET:
            field_dict["ToolWaitHardLimitMinutes"] = tool_wait_hard_limit_minutes
        if max_runtime_minutes is not UNSET:
            field_dict["MaxRuntimeMinutes"] = max_runtime_minutes
        if first_output_minutes is not UNSET:
            field_dict["FirstOutputMinutes"] = first_output_minutes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_stall_threshold_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        stall_threshold_minutes = _parse_stall_threshold_minutes(d.pop("StallThresholdMinutes", UNSET))

        def _parse_tool_wait_hard_limit_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        tool_wait_hard_limit_minutes = _parse_tool_wait_hard_limit_minutes(d.pop("ToolWaitHardLimitMinutes", UNSET))

        def _parse_max_runtime_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_runtime_minutes = _parse_max_runtime_minutes(d.pop("MaxRuntimeMinutes", UNSET))

        def _parse_first_output_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_output_minutes = _parse_first_output_minutes(d.pop("FirstOutputMinutes", UNSET))

        model_profile_timeouts_input = cls(
            stall_threshold_minutes=stall_threshold_minutes,
            tool_wait_hard_limit_minutes=tool_wait_hard_limit_minutes,
            max_runtime_minutes=max_runtime_minutes,
            first_output_minutes=first_output_minutes,
        )

        model_profile_timeouts_input.additional_properties = d
        return model_profile_timeouts_input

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
