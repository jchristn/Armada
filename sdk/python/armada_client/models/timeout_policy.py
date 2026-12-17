from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.timeout_source_enum import TimeoutSourceEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="TimeoutPolicy")

_WIRE_NAMES = camel_names(
    "SpeedScale",
    "StallThresholdMinutes",
    "StallThresholdSource",
    "ToolWaitHardLimitMinutes",
    "ToolWaitHardLimitSource",
    "MaxRuntimeMinutes",
    "MaxRuntimeSource",
    "FirstOutputMinutes",
    "FirstOutputSource",
    "ModelProfileId",
)


@_attrs_define
class TimeoutPolicy:
    """
    Attributes:
        speed_scale (float):
        stall_threshold_minutes (int):
        stall_threshold_source (TimeoutSourceEnum):
        tool_wait_hard_limit_minutes (int):
        tool_wait_hard_limit_source (TimeoutSourceEnum):
        max_runtime_minutes (int):
        max_runtime_source (TimeoutSourceEnum):
        first_output_minutes (int):
        first_output_source (TimeoutSourceEnum):
        model_profile_id (None | str | Unset):
    """

    speed_scale: float
    stall_threshold_minutes: int
    stall_threshold_source: TimeoutSourceEnum
    tool_wait_hard_limit_minutes: int
    tool_wait_hard_limit_source: TimeoutSourceEnum
    max_runtime_minutes: int
    max_runtime_source: TimeoutSourceEnum
    first_output_minutes: int
    first_output_source: TimeoutSourceEnum
    model_profile_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        speed_scale = self.speed_scale

        stall_threshold_minutes = self.stall_threshold_minutes

        stall_threshold_source = self.stall_threshold_source.value

        tool_wait_hard_limit_minutes = self.tool_wait_hard_limit_minutes

        tool_wait_hard_limit_source = self.tool_wait_hard_limit_source.value

        max_runtime_minutes = self.max_runtime_minutes

        max_runtime_source = self.max_runtime_source.value

        first_output_minutes = self.first_output_minutes

        first_output_source = self.first_output_source.value

        model_profile_id: None | str | Unset
        if isinstance(self.model_profile_id, Unset):
            model_profile_id = UNSET
        else:
            model_profile_id = self.model_profile_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SpeedScale": speed_scale,
                "StallThresholdMinutes": stall_threshold_minutes,
                "StallThresholdSource": stall_threshold_source,
                "ToolWaitHardLimitMinutes": tool_wait_hard_limit_minutes,
                "ToolWaitHardLimitSource": tool_wait_hard_limit_source,
                "MaxRuntimeMinutes": max_runtime_minutes,
                "MaxRuntimeSource": max_runtime_source,
                "FirstOutputMinutes": first_output_minutes,
                "FirstOutputSource": first_output_source,
            }
        )
        if model_profile_id is not UNSET:
            field_dict["ModelProfileId"] = model_profile_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        speed_scale = d.pop("SpeedScale")

        stall_threshold_minutes = d.pop("StallThresholdMinutes")

        stall_threshold_source = TimeoutSourceEnum(d.pop("StallThresholdSource"))

        tool_wait_hard_limit_minutes = d.pop("ToolWaitHardLimitMinutes")

        tool_wait_hard_limit_source = TimeoutSourceEnum(d.pop("ToolWaitHardLimitSource"))

        max_runtime_minutes = d.pop("MaxRuntimeMinutes")

        max_runtime_source = TimeoutSourceEnum(d.pop("MaxRuntimeSource"))

        first_output_minutes = d.pop("FirstOutputMinutes")

        first_output_source = TimeoutSourceEnum(d.pop("FirstOutputSource"))

        def _parse_model_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_profile_id = _parse_model_profile_id(d.pop("ModelProfileId", UNSET))

        timeout_policy = cls(
            speed_scale=speed_scale,
            stall_threshold_minutes=stall_threshold_minutes,
            stall_threshold_source=stall_threshold_source,
            tool_wait_hard_limit_minutes=tool_wait_hard_limit_minutes,
            tool_wait_hard_limit_source=tool_wait_hard_limit_source,
            max_runtime_minutes=max_runtime_minutes,
            max_runtime_source=max_runtime_source,
            first_output_minutes=first_output_minutes,
            first_output_source=first_output_source,
            model_profile_id=model_profile_id,
        )

        timeout_policy.additional_properties = d
        return timeout_policy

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
