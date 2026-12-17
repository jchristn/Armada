from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..wire import camel_names

T = TypeVar("T", bound="RuntimeLoginRuntimeCount")

_WIRE_NAMES = camel_names(
    "Runtime",
    "Count",
    "SignedIn",
)


@_attrs_define
class RuntimeLoginRuntimeCount:
    """
    Attributes:
        runtime (AgentRuntimeEnum):
        count (int):
        signed_in (int):
    """

    runtime: AgentRuntimeEnum
    count: int
    signed_in: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        runtime = self.runtime.value

        count = self.count

        signed_in = self.signed_in

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Runtime": runtime,
                "Count": count,
                "SignedIn": signed_in,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        runtime = AgentRuntimeEnum(d.pop("Runtime"))

        count = d.pop("Count")

        signed_in = d.pop("SignedIn")

        runtime_login_runtime_count = cls(
            runtime=runtime,
            count=count,
            signed_in=signed_in,
        )

        runtime_login_runtime_count.additional_properties = d
        return runtime_login_runtime_count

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
