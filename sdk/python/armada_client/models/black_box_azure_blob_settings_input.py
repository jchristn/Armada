from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxAzureBlobSettingsInput")

_WIRE_NAMES = camel_names(
    "AccountName",
    "Container",
    "AccessKey",
    "AccessKeySecret",
    "ConnectionString",
    "ConnectionStringSecret",
    "Endpoint",
)


@_attrs_define
class BlackBoxAzureBlobSettingsInput:
    """
    Attributes:
        account_name (None | str | Unset):
        container (None | str | Unset):
        access_key (None | str | Unset):
        access_key_secret (None | str | Unset):
        connection_string (None | str | Unset):
        connection_string_secret (None | str | Unset):
        endpoint (None | str | Unset):
    """

    account_name: None | str | Unset = UNSET
    container: None | str | Unset = UNSET
    access_key: None | str | Unset = UNSET
    access_key_secret: None | str | Unset = UNSET
    connection_string: None | str | Unset = UNSET
    connection_string_secret: None | str | Unset = UNSET
    endpoint: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        account_name: None | str | Unset
        if isinstance(self.account_name, Unset):
            account_name = UNSET
        else:
            account_name = self.account_name

        container: None | str | Unset
        if isinstance(self.container, Unset):
            container = UNSET
        else:
            container = self.container

        access_key: None | str | Unset
        if isinstance(self.access_key, Unset):
            access_key = UNSET
        else:
            access_key = self.access_key

        access_key_secret: None | str | Unset
        if isinstance(self.access_key_secret, Unset):
            access_key_secret = UNSET
        else:
            access_key_secret = self.access_key_secret

        connection_string: None | str | Unset
        if isinstance(self.connection_string, Unset):
            connection_string = UNSET
        else:
            connection_string = self.connection_string

        connection_string_secret: None | str | Unset
        if isinstance(self.connection_string_secret, Unset):
            connection_string_secret = UNSET
        else:
            connection_string_secret = self.connection_string_secret

        endpoint: None | str | Unset
        if isinstance(self.endpoint, Unset):
            endpoint = UNSET
        else:
            endpoint = self.endpoint

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if account_name is not UNSET:
            field_dict["AccountName"] = account_name
        if container is not UNSET:
            field_dict["Container"] = container
        if access_key is not UNSET:
            field_dict["AccessKey"] = access_key
        if access_key_secret is not UNSET:
            field_dict["AccessKeySecret"] = access_key_secret
        if connection_string is not UNSET:
            field_dict["ConnectionString"] = connection_string
        if connection_string_secret is not UNSET:
            field_dict["ConnectionStringSecret"] = connection_string_secret
        if endpoint is not UNSET:
            field_dict["Endpoint"] = endpoint

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_account_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_name = _parse_account_name(d.pop("AccountName", UNSET))

        def _parse_container(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        container = _parse_container(d.pop("Container", UNSET))

        def _parse_access_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        access_key = _parse_access_key(d.pop("AccessKey", UNSET))

        def _parse_access_key_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        access_key_secret = _parse_access_key_secret(d.pop("AccessKeySecret", UNSET))

        def _parse_connection_string(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        connection_string = _parse_connection_string(d.pop("ConnectionString", UNSET))

        def _parse_connection_string_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        connection_string_secret = _parse_connection_string_secret(d.pop("ConnectionStringSecret", UNSET))

        def _parse_endpoint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        endpoint = _parse_endpoint(d.pop("Endpoint", UNSET))

        black_box_azure_blob_settings_input = cls(
            account_name=account_name,
            container=container,
            access_key=access_key,
            access_key_secret=access_key_secret,
            connection_string=connection_string,
            connection_string_secret=connection_string_secret,
            endpoint=endpoint,
        )

        black_box_azure_blob_settings_input.additional_properties = d
        return black_box_azure_blob_settings_input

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
