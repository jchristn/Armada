from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..wire import camel_names

T = TypeVar("T", bound="ExecutiveCaptains")

_WIRE_NAMES = camel_names(
    "Allowed",
    "SupportApproval",
    "SupportedRuntimes",
)


@_attrs_define
class ExecutiveCaptains:
    """
    Attributes:
        allowed (int):
        support_approval (int):
        supported_runtimes (list[AgentRuntimeEnum]):
    """

    allowed: int
    support_approval: int
    supported_runtimes: list[AgentRuntimeEnum]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        allowed = self.allowed

        support_approval = self.support_approval

        supported_runtimes = []
        for supported_runtimes_item_data in self.supported_runtimes:
            supported_runtimes_item = supported_runtimes_item_data.value
            supported_runtimes.append(supported_runtimes_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Allowed": allowed,
                "SupportApproval": support_approval,
                "SupportedRuntimes": supported_runtimes,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        allowed = d.pop("Allowed")

        support_approval = d.pop("SupportApproval")

        supported_runtimes = []
        _supported_runtimes = d.pop("SupportedRuntimes")
        for supported_runtimes_item_data in _supported_runtimes:
            supported_runtimes_item = AgentRuntimeEnum(supported_runtimes_item_data)

            supported_runtimes.append(supported_runtimes_item)

        executive_captains = cls(
            allowed=allowed,
            support_approval=support_approval,
            supported_runtimes=supported_runtimes,
        )

        executive_captains.additional_properties = d
        return executive_captains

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
