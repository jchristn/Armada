from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="AgentCardInterface")

_WIRE_NAMES = camel_names(
    "Url",
    "ProtocolBinding",
    "ProtocolVersion",
)


@_attrs_define
class AgentCardInterface:
    """
    Attributes:
        url (str):
        protocol_binding (str):
        protocol_version (str):
    """

    url: str
    protocol_binding: str
    protocol_version: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        url = self.url

        protocol_binding = self.protocol_binding

        protocol_version = self.protocol_version

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Url": url,
                "ProtocolBinding": protocol_binding,
                "ProtocolVersion": protocol_version,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        url = d.pop("Url")

        protocol_binding = d.pop("ProtocolBinding")

        protocol_version = d.pop("ProtocolVersion")

        agent_card_interface = cls(
            url=url,
            protocol_binding=protocol_binding,
            protocol_version=protocol_version,
        )

        agent_card_interface.additional_properties = d
        return agent_card_interface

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
