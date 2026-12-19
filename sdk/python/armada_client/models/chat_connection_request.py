from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.chat_delivery_enum import ChatDeliveryEnum
from ..models.chat_provider_enum import ChatProviderEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ChatConnectionRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Provider",
    "Delivery",
    "Enabled",
    "WorkspaceId",
    "AppId",
    "BotToken",
    "AppToken",
    "ClientSecret",
    "SecretExpiresUtc",
)


@_attrs_define
class ChatConnectionRequest:
    """
    Attributes:
        name (None | str | Unset):
        provider (ChatProviderEnum | None | Unset):
        delivery (ChatDeliveryEnum | None | Unset):
        enabled (bool | None | Unset):
        workspace_id (None | str | Unset):
        app_id (None | str | Unset):
        bot_token (None | str | Unset):
        app_token (None | str | Unset):
        client_secret (None | str | Unset):
        secret_expires_utc (datetime.datetime | None | Unset):
    """

    name: None | str | Unset = UNSET
    provider: ChatProviderEnum | None | Unset = UNSET
    delivery: ChatDeliveryEnum | None | Unset = UNSET
    enabled: bool | None | Unset = UNSET
    workspace_id: None | str | Unset = UNSET
    app_id: None | str | Unset = UNSET
    bot_token: None | str | Unset = UNSET
    app_token: None | str | Unset = UNSET
    client_secret: None | str | Unset = UNSET
    secret_expires_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        provider: None | str | Unset
        if isinstance(self.provider, Unset):
            provider = UNSET
        elif isinstance(self.provider, ChatProviderEnum):
            provider = self.provider.value
        else:
            provider = self.provider

        delivery: None | str | Unset
        if isinstance(self.delivery, Unset):
            delivery = UNSET
        elif isinstance(self.delivery, ChatDeliveryEnum):
            delivery = self.delivery.value
        else:
            delivery = self.delivery

        enabled: bool | None | Unset
        if isinstance(self.enabled, Unset):
            enabled = UNSET
        else:
            enabled = self.enabled

        workspace_id: None | str | Unset
        if isinstance(self.workspace_id, Unset):
            workspace_id = UNSET
        else:
            workspace_id = self.workspace_id

        app_id: None | str | Unset
        if isinstance(self.app_id, Unset):
            app_id = UNSET
        else:
            app_id = self.app_id

        bot_token: None | str | Unset
        if isinstance(self.bot_token, Unset):
            bot_token = UNSET
        else:
            bot_token = self.bot_token

        app_token: None | str | Unset
        if isinstance(self.app_token, Unset):
            app_token = UNSET
        else:
            app_token = self.app_token

        client_secret: None | str | Unset
        if isinstance(self.client_secret, Unset):
            client_secret = UNSET
        else:
            client_secret = self.client_secret

        secret_expires_utc: None | str | Unset
        if isinstance(self.secret_expires_utc, Unset):
            secret_expires_utc = UNSET
        elif isinstance(self.secret_expires_utc, datetime.datetime):
            secret_expires_utc = utc_text(self.secret_expires_utc)
        else:
            secret_expires_utc = self.secret_expires_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if provider is not UNSET:
            field_dict["Provider"] = provider
        if delivery is not UNSET:
            field_dict["Delivery"] = delivery
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if workspace_id is not UNSET:
            field_dict["WorkspaceId"] = workspace_id
        if app_id is not UNSET:
            field_dict["AppId"] = app_id
        if bot_token is not UNSET:
            field_dict["BotToken"] = bot_token
        if app_token is not UNSET:
            field_dict["AppToken"] = app_token
        if client_secret is not UNSET:
            field_dict["ClientSecret"] = client_secret
        if secret_expires_utc is not UNSET:
            field_dict["SecretExpiresUtc"] = secret_expires_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_provider(data: object) -> ChatProviderEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                provider_type_0 = ChatProviderEnum(data)

                return provider_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ChatProviderEnum | None | Unset, data)

        provider = _parse_provider(d.pop("Provider", UNSET))

        def _parse_delivery(data: object) -> ChatDeliveryEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                delivery_type_0 = ChatDeliveryEnum(data)

                return delivery_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ChatDeliveryEnum | None | Unset, data)

        delivery = _parse_delivery(d.pop("Delivery", UNSET))

        def _parse_enabled(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        enabled = _parse_enabled(d.pop("Enabled", UNSET))

        def _parse_workspace_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workspace_id = _parse_workspace_id(d.pop("WorkspaceId", UNSET))

        def _parse_app_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        app_id = _parse_app_id(d.pop("AppId", UNSET))

        def _parse_bot_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        bot_token = _parse_bot_token(d.pop("BotToken", UNSET))

        def _parse_app_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        app_token = _parse_app_token(d.pop("AppToken", UNSET))

        def _parse_client_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        client_secret = _parse_client_secret(d.pop("ClientSecret", UNSET))

        def _parse_secret_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                secret_expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return secret_expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        secret_expires_utc = _parse_secret_expires_utc(d.pop("SecretExpiresUtc", UNSET))

        chat_connection_request = cls(
            name=name,
            provider=provider,
            delivery=delivery,
            enabled=enabled,
            workspace_id=workspace_id,
            app_id=app_id,
            bot_token=bot_token,
            app_token=app_token,
            client_secret=client_secret,
            secret_expires_utc=secret_expires_utc,
        )

        chat_connection_request.additional_properties = d
        return chat_connection_request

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
