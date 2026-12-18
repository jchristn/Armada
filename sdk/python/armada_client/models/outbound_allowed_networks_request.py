from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.outbound_allowed_network_entry import OutboundAllowedNetworkEntry


T = TypeVar("T", bound="OutboundAllowedNetworksRequest")

_WIRE_NAMES = camel_names(
    "Networks",
)


@_attrs_define
class OutboundAllowedNetworksRequest:
    """
    Attributes:
        networks (list[OutboundAllowedNetworkEntry] | Unset):
    """

    networks: list[OutboundAllowedNetworkEntry] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        networks: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.networks, Unset):
            networks = []
            for networks_item_data in self.networks:
                networks_item = networks_item_data.to_dict()
                networks.append(networks_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if networks is not UNSET:
            field_dict["Networks"] = networks

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.outbound_allowed_network_entry import OutboundAllowedNetworkEntry  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _networks = d.pop("Networks", UNSET)
        networks: list[OutboundAllowedNetworkEntry] | Unset = UNSET
        if _networks is not UNSET:
            networks = []
            for networks_item_data in _networks:
                networks_item = OutboundAllowedNetworkEntry.from_dict(networks_item_data)

                networks.append(networks_item)

        outbound_allowed_networks_request = cls(
            networks=networks,
        )

        outbound_allowed_networks_request.additional_properties = d
        return outbound_allowed_networks_request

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
