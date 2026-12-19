from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.chat_connection_state_enum import ChatConnectionStateEnum
from ..models.chat_delivery_enum import ChatDeliveryEnum
from ..models.chat_provider_enum import ChatProviderEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.chat_missing_permission import ChatMissingPermission


T = TypeVar("T", bound="ChatConnection")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Name",
    "Provider",
    "Delivery",
    "Enabled",
    "State",
    "HasCredentials",
    "MissingPermissions",
    "CreatedUtc",
    "LastUpdateUtc",
    "LastError",
    "LastErrorCode",
    "WorkspaceId",
    "WorkspaceName",
    "AppId",
    "BotUserId",
    "SecretExpiresUtc",
    "InboundPath",
    "ConnectedUtc",
    "LastEventUtc",
    "CreatedByUserId",
)


@_attrs_define
class ChatConnection:
    """
    Attributes:
        id (str):
        tenant_id (str):
        name (str):
        provider (ChatProviderEnum):
        delivery (ChatDeliveryEnum):
        enabled (bool):
        state (ChatConnectionStateEnum):
        has_credentials (bool):
        missing_permissions (list[ChatMissingPermission]):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        last_error (None | str | Unset):
        last_error_code (None | str | Unset):
        workspace_id (None | str | Unset):
        workspace_name (None | str | Unset):
        app_id (None | str | Unset):
        bot_user_id (None | str | Unset):
        secret_expires_utc (datetime.datetime | None | Unset):
        inbound_path (None | str | Unset):
        connected_utc (datetime.datetime | None | Unset):
        last_event_utc (datetime.datetime | None | Unset):
        created_by_user_id (None | str | Unset):
    """

    id: str
    tenant_id: str
    name: str
    provider: ChatProviderEnum
    delivery: ChatDeliveryEnum
    enabled: bool
    state: ChatConnectionStateEnum
    has_credentials: bool
    missing_permissions: list[ChatMissingPermission]
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    last_error: None | str | Unset = UNSET
    last_error_code: None | str | Unset = UNSET
    workspace_id: None | str | Unset = UNSET
    workspace_name: None | str | Unset = UNSET
    app_id: None | str | Unset = UNSET
    bot_user_id: None | str | Unset = UNSET
    secret_expires_utc: datetime.datetime | None | Unset = UNSET
    inbound_path: None | str | Unset = UNSET
    connected_utc: datetime.datetime | None | Unset = UNSET
    last_event_utc: datetime.datetime | None | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        name = self.name

        provider = self.provider.value

        delivery = self.delivery.value

        enabled = self.enabled

        state = self.state.value

        has_credentials = self.has_credentials

        missing_permissions = []
        for missing_permissions_item_data in self.missing_permissions:
            missing_permissions_item = missing_permissions_item_data.to_dict()
            missing_permissions.append(missing_permissions_item)

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        last_error: None | str | Unset
        if isinstance(self.last_error, Unset):
            last_error = UNSET
        else:
            last_error = self.last_error

        last_error_code: None | str | Unset
        if isinstance(self.last_error_code, Unset):
            last_error_code = UNSET
        else:
            last_error_code = self.last_error_code

        workspace_id: None | str | Unset
        if isinstance(self.workspace_id, Unset):
            workspace_id = UNSET
        else:
            workspace_id = self.workspace_id

        workspace_name: None | str | Unset
        if isinstance(self.workspace_name, Unset):
            workspace_name = UNSET
        else:
            workspace_name = self.workspace_name

        app_id: None | str | Unset
        if isinstance(self.app_id, Unset):
            app_id = UNSET
        else:
            app_id = self.app_id

        bot_user_id: None | str | Unset
        if isinstance(self.bot_user_id, Unset):
            bot_user_id = UNSET
        else:
            bot_user_id = self.bot_user_id

        secret_expires_utc: None | str | Unset
        if isinstance(self.secret_expires_utc, Unset):
            secret_expires_utc = UNSET
        elif isinstance(self.secret_expires_utc, datetime.datetime):
            secret_expires_utc = utc_text(self.secret_expires_utc)
        else:
            secret_expires_utc = self.secret_expires_utc

        inbound_path: None | str | Unset
        if isinstance(self.inbound_path, Unset):
            inbound_path = UNSET
        else:
            inbound_path = self.inbound_path

        connected_utc: None | str | Unset
        if isinstance(self.connected_utc, Unset):
            connected_utc = UNSET
        elif isinstance(self.connected_utc, datetime.datetime):
            connected_utc = utc_text(self.connected_utc)
        else:
            connected_utc = self.connected_utc

        last_event_utc: None | str | Unset
        if isinstance(self.last_event_utc, Unset):
            last_event_utc = UNSET
        elif isinstance(self.last_event_utc, datetime.datetime):
            last_event_utc = utc_text(self.last_event_utc)
        else:
            last_event_utc = self.last_event_utc

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Name": name,
                "Provider": provider,
                "Delivery": delivery,
                "Enabled": enabled,
                "State": state,
                "HasCredentials": has_credentials,
                "MissingPermissions": missing_permissions,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if last_error is not UNSET:
            field_dict["LastError"] = last_error
        if last_error_code is not UNSET:
            field_dict["LastErrorCode"] = last_error_code
        if workspace_id is not UNSET:
            field_dict["WorkspaceId"] = workspace_id
        if workspace_name is not UNSET:
            field_dict["WorkspaceName"] = workspace_name
        if app_id is not UNSET:
            field_dict["AppId"] = app_id
        if bot_user_id is not UNSET:
            field_dict["BotUserId"] = bot_user_id
        if secret_expires_utc is not UNSET:
            field_dict["SecretExpiresUtc"] = secret_expires_utc
        if inbound_path is not UNSET:
            field_dict["InboundPath"] = inbound_path
        if connected_utc is not UNSET:
            field_dict["ConnectedUtc"] = connected_utc
        if last_event_utc is not UNSET:
            field_dict["LastEventUtc"] = last_event_utc
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.chat_missing_permission import ChatMissingPermission  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        name = d.pop("Name")

        provider = ChatProviderEnum(d.pop("Provider"))

        delivery = ChatDeliveryEnum(d.pop("Delivery"))

        enabled = d.pop("Enabled")

        state = ChatConnectionStateEnum(d.pop("State"))

        has_credentials = d.pop("HasCredentials")

        missing_permissions = []
        _missing_permissions = d.pop("MissingPermissions")
        for missing_permissions_item_data in _missing_permissions:
            missing_permissions_item = ChatMissingPermission.from_dict(missing_permissions_item_data)

            missing_permissions.append(missing_permissions_item)

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_last_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_error = _parse_last_error(d.pop("LastError", UNSET))

        def _parse_last_error_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_error_code = _parse_last_error_code(d.pop("LastErrorCode", UNSET))

        def _parse_workspace_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workspace_id = _parse_workspace_id(d.pop("WorkspaceId", UNSET))

        def _parse_workspace_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        workspace_name = _parse_workspace_name(d.pop("WorkspaceName", UNSET))

        def _parse_app_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        app_id = _parse_app_id(d.pop("AppId", UNSET))

        def _parse_bot_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        bot_user_id = _parse_bot_user_id(d.pop("BotUserId", UNSET))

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

        def _parse_inbound_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        inbound_path = _parse_inbound_path(d.pop("InboundPath", UNSET))

        def _parse_connected_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                connected_utc_type_0 = datetime.datetime.fromisoformat(data)

                return connected_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        connected_utc = _parse_connected_utc(d.pop("ConnectedUtc", UNSET))

        def _parse_last_event_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_event_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_event_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_event_utc = _parse_last_event_utc(d.pop("LastEventUtc", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        chat_connection = cls(
            id=id,
            tenant_id=tenant_id,
            name=name,
            provider=provider,
            delivery=delivery,
            enabled=enabled,
            state=state,
            has_credentials=has_credentials,
            missing_permissions=missing_permissions,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            last_error=last_error,
            last_error_code=last_error_code,
            workspace_id=workspace_id,
            workspace_name=workspace_name,
            app_id=app_id,
            bot_user_id=bot_user_id,
            secret_expires_utc=secret_expires_utc,
            inbound_path=inbound_path,
            connected_utc=connected_utc,
            last_event_utc=last_event_utc,
            created_by_user_id=created_by_user_id,
        )

        chat_connection.additional_properties = d
        return chat_connection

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
