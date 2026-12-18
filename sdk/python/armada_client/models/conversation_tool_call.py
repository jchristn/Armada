from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ConversationToolCall")

_WIRE_NAMES = camel_names(
    "Id",
    "MessageId",
    "ConversationId",
    "ToolName",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "CallId",
    "ArgumentsText",
    "ResultText",
    "Ok",
    "ElapsedMs",
    "PermissionDenied",
)


@_attrs_define
class ConversationToolCall:
    """
    Attributes:
        id (str):
        message_id (str):
        conversation_id (str):
        tool_name (str):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        call_id (None | str | Unset):
        arguments_text (None | str | Unset):
        result_text (None | str | Unset):
        ok (bool | None | Unset):
        elapsed_ms (int | None | Unset):
        permission_denied (bool | None | Unset):
    """

    id: str
    message_id: str
    conversation_id: str
    tool_name: str
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    call_id: None | str | Unset = UNSET
    arguments_text: None | str | Unset = UNSET
    result_text: None | str | Unset = UNSET
    ok: bool | None | Unset = UNSET
    elapsed_ms: int | None | Unset = UNSET
    permission_denied: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        message_id = self.message_id

        conversation_id = self.conversation_id

        tool_name = self.tool_name

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        call_id: None | str | Unset
        if isinstance(self.call_id, Unset):
            call_id = UNSET
        else:
            call_id = self.call_id

        arguments_text: None | str | Unset
        if isinstance(self.arguments_text, Unset):
            arguments_text = UNSET
        else:
            arguments_text = self.arguments_text

        result_text: None | str | Unset
        if isinstance(self.result_text, Unset):
            result_text = UNSET
        else:
            result_text = self.result_text

        ok: bool | None | Unset
        if isinstance(self.ok, Unset):
            ok = UNSET
        else:
            ok = self.ok

        elapsed_ms: int | None | Unset
        if isinstance(self.elapsed_ms, Unset):
            elapsed_ms = UNSET
        else:
            elapsed_ms = self.elapsed_ms

        permission_denied: bool | None | Unset
        if isinstance(self.permission_denied, Unset):
            permission_denied = UNSET
        else:
            permission_denied = self.permission_denied

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "MessageId": message_id,
                "ConversationId": conversation_id,
                "ToolName": tool_name,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if call_id is not UNSET:
            field_dict["CallId"] = call_id
        if arguments_text is not UNSET:
            field_dict["ArgumentsText"] = arguments_text
        if result_text is not UNSET:
            field_dict["ResultText"] = result_text
        if ok is not UNSET:
            field_dict["Ok"] = ok
        if elapsed_ms is not UNSET:
            field_dict["ElapsedMs"] = elapsed_ms
        if permission_denied is not UNSET:
            field_dict["PermissionDenied"] = permission_denied

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        message_id = d.pop("MessageId")

        conversation_id = d.pop("ConversationId")

        tool_name = d.pop("ToolName")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_call_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        call_id = _parse_call_id(d.pop("CallId", UNSET))

        def _parse_arguments_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        arguments_text = _parse_arguments_text(d.pop("ArgumentsText", UNSET))

        def _parse_result_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        result_text = _parse_result_text(d.pop("ResultText", UNSET))

        def _parse_ok(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        ok = _parse_ok(d.pop("Ok", UNSET))

        def _parse_elapsed_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        elapsed_ms = _parse_elapsed_ms(d.pop("ElapsedMs", UNSET))

        def _parse_permission_denied(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        permission_denied = _parse_permission_denied(d.pop("PermissionDenied", UNSET))

        conversation_tool_call = cls(
            id=id,
            message_id=message_id,
            conversation_id=conversation_id,
            tool_name=tool_name,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            call_id=call_id,
            arguments_text=arguments_text,
            result_text=result_text,
            ok=ok,
            elapsed_ms=elapsed_ms,
            permission_denied=permission_denied,
        )

        conversation_tool_call.additional_properties = d
        return conversation_tool_call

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
