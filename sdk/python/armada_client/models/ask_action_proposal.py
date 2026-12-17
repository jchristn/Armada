from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.ask_proposal_source_enum import AskProposalSourceEnum
from ..models.ask_proposal_status_enum import AskProposalStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="AskActionProposal")

_WIRE_NAMES = camel_names(
    "Id",
    "ThreadId",
    "ToolName",
    "ArgumentsText",
    "SummaryText",
    "Source",
    "Status",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "MessageId",
    "ResultText",
    "ErrorText",
    "DecidedByUserId",
    "DecidedUtc",
    "ExecutedUtc",
    "ExpiresUtc",
)


@_attrs_define
class AskActionProposal:
    """
    Attributes:
        id (str):
        thread_id (str):
        tool_name (str):
        arguments_text (str):
        summary_text (str):
        source (AskProposalSourceEnum):
        status (AskProposalStatusEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        message_id (None | str | Unset):
        result_text (None | str | Unset):
        error_text (None | str | Unset):
        decided_by_user_id (None | str | Unset):
        decided_utc (datetime.datetime | None | Unset):
        executed_utc (datetime.datetime | None | Unset):
        expires_utc (datetime.datetime | None | Unset):
    """

    id: str
    thread_id: str
    tool_name: str
    arguments_text: str
    summary_text: str
    source: AskProposalSourceEnum
    status: AskProposalStatusEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    message_id: None | str | Unset = UNSET
    result_text: None | str | Unset = UNSET
    error_text: None | str | Unset = UNSET
    decided_by_user_id: None | str | Unset = UNSET
    decided_utc: datetime.datetime | None | Unset = UNSET
    executed_utc: datetime.datetime | None | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        thread_id = self.thread_id

        tool_name = self.tool_name

        arguments_text = self.arguments_text

        summary_text = self.summary_text

        source = self.source.value

        status = self.status.value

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

        message_id: None | str | Unset
        if isinstance(self.message_id, Unset):
            message_id = UNSET
        else:
            message_id = self.message_id

        result_text: None | str | Unset
        if isinstance(self.result_text, Unset):
            result_text = UNSET
        else:
            result_text = self.result_text

        error_text: None | str | Unset
        if isinstance(self.error_text, Unset):
            error_text = UNSET
        else:
            error_text = self.error_text

        decided_by_user_id: None | str | Unset
        if isinstance(self.decided_by_user_id, Unset):
            decided_by_user_id = UNSET
        else:
            decided_by_user_id = self.decided_by_user_id

        decided_utc: None | str | Unset
        if isinstance(self.decided_utc, Unset):
            decided_utc = UNSET
        elif isinstance(self.decided_utc, datetime.datetime):
            decided_utc = utc_text(self.decided_utc)
        else:
            decided_utc = self.decided_utc

        executed_utc: None | str | Unset
        if isinstance(self.executed_utc, Unset):
            executed_utc = UNSET
        elif isinstance(self.executed_utc, datetime.datetime):
            executed_utc = utc_text(self.executed_utc)
        else:
            executed_utc = self.executed_utc

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "ThreadId": thread_id,
                "ToolName": tool_name,
                "ArgumentsText": arguments_text,
                "SummaryText": summary_text,
                "Source": source,
                "Status": status,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if message_id is not UNSET:
            field_dict["MessageId"] = message_id
        if result_text is not UNSET:
            field_dict["ResultText"] = result_text
        if error_text is not UNSET:
            field_dict["ErrorText"] = error_text
        if decided_by_user_id is not UNSET:
            field_dict["DecidedByUserId"] = decided_by_user_id
        if decided_utc is not UNSET:
            field_dict["DecidedUtc"] = decided_utc
        if executed_utc is not UNSET:
            field_dict["ExecutedUtc"] = executed_utc
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        thread_id = d.pop("ThreadId")

        tool_name = d.pop("ToolName")

        arguments_text = d.pop("ArgumentsText")

        summary_text = d.pop("SummaryText")

        source = AskProposalSourceEnum(d.pop("Source"))

        status = AskProposalStatusEnum(d.pop("Status"))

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

        def _parse_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_id = _parse_message_id(d.pop("MessageId", UNSET))

        def _parse_result_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        result_text = _parse_result_text(d.pop("ResultText", UNSET))

        def _parse_error_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error_text = _parse_error_text(d.pop("ErrorText", UNSET))

        def _parse_decided_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        decided_by_user_id = _parse_decided_by_user_id(d.pop("DecidedByUserId", UNSET))

        def _parse_decided_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                decided_utc_type_0 = datetime.datetime.fromisoformat(data)

                return decided_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        decided_utc = _parse_decided_utc(d.pop("DecidedUtc", UNSET))

        def _parse_executed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                executed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return executed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        executed_utc = _parse_executed_utc(d.pop("ExecutedUtc", UNSET))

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

        ask_action_proposal = cls(
            id=id,
            thread_id=thread_id,
            tool_name=tool_name,
            arguments_text=arguments_text,
            summary_text=summary_text,
            source=source,
            status=status,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            message_id=message_id,
            result_text=result_text,
            error_text=error_text,
            decided_by_user_id=decided_by_user_id,
            decided_utc=decided_utc,
            executed_utc=executed_utc,
            expires_utc=expires_utc,
        )

        ask_action_proposal.additional_properties = d
        return ask_action_proposal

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
