from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.outbound_allowed_network import OutboundAllowedNetwork


T = TypeVar("T", bound="OutboundAllowedNetworks")

_WIRE_NAMES = camel_names(
    "TenantId",
    "IgnoredInHostedMode",
    "Networks",
)


@_attrs_define
class OutboundAllowedNetworks:
    """
    Attributes:
        tenant_id (str):
        ignored_in_hosted_mode (bool):
        networks (list[OutboundAllowedNetwork]):
    """

    tenant_id: str
    ignored_in_hosted_mode: bool
    networks: list[OutboundAllowedNetwork]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id = self.tenant_id

        ignored_in_hosted_mode = self.ignored_in_hosted_mode

        networks = []
        for networks_item_data in self.networks:
            networks_item = networks_item_data.to_dict()
            networks.append(networks_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TenantId": tenant_id,
                "IgnoredInHostedMode": ignored_in_hosted_mode,
                "Networks": networks,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.outbound_allowed_network import OutboundAllowedNetwork  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tenant_id = d.pop("TenantId")

        ignored_in_hosted_mode = d.pop("IgnoredInHostedMode")

        networks = []
        _networks = d.pop("Networks")
        for networks_item_data in _networks:
            networks_item = OutboundAllowedNetwork.from_dict(networks_item_data)

            networks.append(networks_item)

        outbound_allowed_networks = cls(
            tenant_id=tenant_id,
            ignored_in_hosted_mode=ignored_in_hosted_mode,
            networks=networks,
        )

        outbound_allowed_networks.additional_properties = d
        return outbound_allowed_networks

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
