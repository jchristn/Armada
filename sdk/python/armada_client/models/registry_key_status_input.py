from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.registry_key_state_enum import RegistryKeyStateEnum
from ..models.registry_key_window_enum import RegistryKeyWindowEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RegistryKeyStatusInput")

_WIRE_NAMES = camel_names(
    "SecretId",
    "SecretName",
    "ExpiresUtc",
    "IssuedUtc",
    "Window",
    "State",
    "SuspectReason",
    "KeyPageUrl",
    "ChatConnectionId",
    "RegistryIds",
    "BlockedReleaseIds",
)


@_attrs_define
class RegistryKeyStatusInput:
    """
    Attributes:
        secret_id (str | Unset):
        secret_name (None | str | Unset):
        expires_utc (datetime.datetime | None | Unset):
        issued_utc (datetime.datetime | Unset):
        window (RegistryKeyWindowEnum | Unset):
        state (RegistryKeyStateEnum | Unset):
        suspect_reason (None | str | Unset):
        key_page_url (None | str | Unset):
        chat_connection_id (None | str | Unset):
        registry_ids (list[str] | Unset):
        blocked_release_ids (list[str] | Unset):
    """

    secret_id: str | Unset = UNSET
    secret_name: None | str | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    issued_utc: datetime.datetime | Unset = UNSET
    window: RegistryKeyWindowEnum | Unset = UNSET
    state: RegistryKeyStateEnum | Unset = UNSET
    suspect_reason: None | str | Unset = UNSET
    key_page_url: None | str | Unset = UNSET
    chat_connection_id: None | str | Unset = UNSET
    registry_ids: list[str] | Unset = UNSET
    blocked_release_ids: list[str] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        secret_id = self.secret_id

        secret_name: None | str | Unset
        if isinstance(self.secret_name, Unset):
            secret_name = UNSET
        else:
            secret_name = self.secret_name

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        issued_utc: str | Unset = UNSET
        if not isinstance(self.issued_utc, Unset):
            issued_utc = utc_text(self.issued_utc)

        window: str | Unset = UNSET
        if not isinstance(self.window, Unset):
            window = self.window.value

        state: str | Unset = UNSET
        if not isinstance(self.state, Unset):
            state = self.state.value

        suspect_reason: None | str | Unset
        if isinstance(self.suspect_reason, Unset):
            suspect_reason = UNSET
        else:
            suspect_reason = self.suspect_reason

        key_page_url: None | str | Unset
        if isinstance(self.key_page_url, Unset):
            key_page_url = UNSET
        else:
            key_page_url = self.key_page_url

        chat_connection_id: None | str | Unset
        if isinstance(self.chat_connection_id, Unset):
            chat_connection_id = UNSET
        else:
            chat_connection_id = self.chat_connection_id

        registry_ids: list[str] | Unset = UNSET
        if not isinstance(self.registry_ids, Unset):
            registry_ids = self.registry_ids

        blocked_release_ids: list[str] | Unset = UNSET
        if not isinstance(self.blocked_release_ids, Unset):
            blocked_release_ids = self.blocked_release_ids

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if secret_id is not UNSET:
            field_dict["SecretId"] = secret_id
        if secret_name is not UNSET:
            field_dict["SecretName"] = secret_name
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if issued_utc is not UNSET:
            field_dict["IssuedUtc"] = issued_utc
        if window is not UNSET:
            field_dict["Window"] = window
        if state is not UNSET:
            field_dict["State"] = state
        if suspect_reason is not UNSET:
            field_dict["SuspectReason"] = suspect_reason
        if key_page_url is not UNSET:
            field_dict["KeyPageUrl"] = key_page_url
        if chat_connection_id is not UNSET:
            field_dict["ChatConnectionId"] = chat_connection_id
        if registry_ids is not UNSET:
            field_dict["RegistryIds"] = registry_ids
        if blocked_release_ids is not UNSET:
            field_dict["BlockedReleaseIds"] = blocked_release_ids

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        secret_id = d.pop("SecretId", UNSET)

        def _parse_secret_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        secret_name = _parse_secret_name(d.pop("SecretName", UNSET))

        def _parse_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        expires_utc = _parse_expires_utc(d.pop("ExpiresUtc", UNSET))

        _issued_utc = d.pop("IssuedUtc", UNSET)
        issued_utc: datetime.datetime | Unset
        if isinstance(_issued_utc, Unset):
            issued_utc = UNSET
        else:
            issued_utc = datetime.datetime.fromisoformat(_issued_utc)

        _window = d.pop("Window", UNSET)
        window: RegistryKeyWindowEnum | Unset
        if isinstance(_window, Unset):
            window = UNSET
        else:
            window = RegistryKeyWindowEnum(_window)

        _state = d.pop("State", UNSET)
        state: RegistryKeyStateEnum | Unset
        if isinstance(_state, Unset):
            state = UNSET
        else:
            state = RegistryKeyStateEnum(_state)

        def _parse_suspect_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        suspect_reason = _parse_suspect_reason(d.pop("SuspectReason", UNSET))

        def _parse_key_page_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        key_page_url = _parse_key_page_url(d.pop("KeyPageUrl", UNSET))

        def _parse_chat_connection_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        chat_connection_id = _parse_chat_connection_id(d.pop("ChatConnectionId", UNSET))

        registry_ids = cast(list[str], d.pop("RegistryIds", UNSET))

        blocked_release_ids = cast(list[str], d.pop("BlockedReleaseIds", UNSET))

        registry_key_status_input = cls(
            secret_id=secret_id,
            secret_name=secret_name,
            expires_utc=expires_utc,
            issued_utc=issued_utc,
            window=window,
            state=state,
            suspect_reason=suspect_reason,
            key_page_url=key_page_url,
            chat_connection_id=chat_connection_id,
            registry_ids=registry_ids,
            blocked_release_ids=blocked_release_ids,
        )

        registry_key_status_input.additional_properties = d
        return registry_key_status_input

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
