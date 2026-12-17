from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="RemoteTunnelCapabilityManifest")

_WIRE_NAMES = camel_names(
    "ProtocolVersion",
    "ArmadaVersion",
    "Features",
)


@_attrs_define
class RemoteTunnelCapabilityManifest:
    """
    Attributes:
        protocol_version (str):
        armada_version (str):
        features (list[str]):
    """

    protocol_version: str
    armada_version: str
    features: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        protocol_version = self.protocol_version

        armada_version = self.armada_version

        features = self.features

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ProtocolVersion": protocol_version,
                "ArmadaVersion": armada_version,
                "Features": features,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        protocol_version = d.pop("ProtocolVersion")

        armada_version = d.pop("ArmadaVersion")

        features = cast(list[str], d.pop("Features"))

        remote_tunnel_capability_manifest = cls(
            protocol_version=protocol_version,
            armada_version=armada_version,
            features=features,
        )

        remote_tunnel_capability_manifest.additional_properties = d
        return remote_tunnel_capability_manifest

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
