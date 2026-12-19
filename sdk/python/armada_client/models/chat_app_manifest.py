from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.chat_provider_enum import ChatProviderEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ChatAppManifest")

_WIRE_NAMES = camel_names(
    "Provider",
    "Content",
    "CreateUrl",
    "MessagingEndpoint",
    "Package",
    "PackageFileName",
    "Note",
)


@_attrs_define
class ChatAppManifest:
    """
    Attributes:
        provider (ChatProviderEnum):
        content (str):
        create_url (str):
        messaging_endpoint (None | str | Unset):
        package (None | str | Unset):
        package_file_name (None | str | Unset):
        note (None | str | Unset):
    """

    provider: ChatProviderEnum
    content: str
    create_url: str
    messaging_endpoint: None | str | Unset = UNSET
    package: None | str | Unset = UNSET
    package_file_name: None | str | Unset = UNSET
    note: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        provider = self.provider.value

        content = self.content

        create_url = self.create_url

        messaging_endpoint: None | str | Unset
        if isinstance(self.messaging_endpoint, Unset):
            messaging_endpoint = UNSET
        else:
            messaging_endpoint = self.messaging_endpoint

        package: None | str | Unset
        if isinstance(self.package, Unset):
            package = UNSET
        else:
            package = self.package

        package_file_name: None | str | Unset
        if isinstance(self.package_file_name, Unset):
            package_file_name = UNSET
        else:
            package_file_name = self.package_file_name

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Provider": provider,
                "Content": content,
                "CreateUrl": create_url,
            }
        )
        if messaging_endpoint is not UNSET:
            field_dict["MessagingEndpoint"] = messaging_endpoint
        if package is not UNSET:
            field_dict["Package"] = package
        if package_file_name is not UNSET:
            field_dict["PackageFileName"] = package_file_name
        if note is not UNSET:
            field_dict["Note"] = note

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        provider = ChatProviderEnum(d.pop("Provider"))

        content = d.pop("Content")

        create_url = d.pop("CreateUrl")

        def _parse_messaging_endpoint(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        messaging_endpoint = _parse_messaging_endpoint(d.pop("MessagingEndpoint", UNSET))

        def _parse_package(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        package = _parse_package(d.pop("Package", UNSET))

        def _parse_package_file_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        package_file_name = _parse_package_file_name(d.pop("PackageFileName", UNSET))

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        chat_app_manifest = cls(
            provider=provider,
            content=content,
            create_url=create_url,
            messaging_endpoint=messaging_endpoint,
            package=package,
            package_file_name=package_file_name,
            note=note,
        )

        chat_app_manifest.additional_properties = d
        return chat_app_manifest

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
