from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.credential_client_enum import CredentialClientEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="UpgradeReportSeenRequest")

_WIRE_NAMES = camel_names(
    "Client",
)


@_attrs_define
class UpgradeReportSeenRequest:
    """
    Attributes:
        client (CredentialClientEnum | Unset):
    """

    client: CredentialClientEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        client: str | Unset = UNSET
        if not isinstance(self.client, Unset):
            client = self.client.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if client is not UNSET:
            field_dict["Client"] = client

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _client = d.pop("Client", UNSET)
        client: CredentialClientEnum | Unset
        if isinstance(_client, Unset):
            client = UNSET
        else:
            client = CredentialClientEnum(_client)

        upgrade_report_seen_request = cls(
            client=client,
        )

        upgrade_report_seen_request.additional_properties = d
        return upgrade_report_seen_request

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
