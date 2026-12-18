from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.remote_agent_state_enum import RemoteAgentStateEnum
from ..models.remote_protocol_enum import RemoteProtocolEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RemoteAgent")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Protocol",
    "Endpoint",
    "State",
    "CardSigned",
    "CardVerified",
    "PendingCardVerified",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "McpTool",
    "CredentialSecretId",
    "CardJson",
    "CardETag",
    "CardNote",
    "PendingCardJson",
    "CardFetchedUtc",
    "CardRefreshUtc",
    "AnnouncedByPeerId",
    "AnnouncementExpiresUtc",
    "AcceptedUtc",
    "LastError",
)


@_attrs_define
class RemoteAgent:
    """
    Attributes:
        employee_id (str):
        protocol (RemoteProtocolEnum):
        endpoint (str):
        state (RemoteAgentStateEnum):
        card_signed (bool):
        card_verified (bool):
        pending_card_verified (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        mcp_tool (None | str | Unset):
        credential_secret_id (None | str | Unset):
        card_json (None | str | Unset):
        card_e_tag (None | str | Unset):
        card_note (None | str | Unset):
        pending_card_json (None | str | Unset):
        card_fetched_utc (datetime.datetime | None | Unset):
        card_refresh_utc (datetime.datetime | None | Unset):
        announced_by_peer_id (None | str | Unset):
        announcement_expires_utc (datetime.datetime | None | Unset):
        accepted_utc (datetime.datetime | None | Unset):
        last_error (None | str | Unset):
    """

    employee_id: str
    protocol: RemoteProtocolEnum
    endpoint: str
    state: RemoteAgentStateEnum
    card_signed: bool
    card_verified: bool
    pending_card_verified: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    mcp_tool: None | str | Unset = UNSET
    credential_secret_id: None | str | Unset = UNSET
    card_json: None | str | Unset = UNSET
    card_e_tag: None | str | Unset = UNSET
    card_note: None | str | Unset = UNSET
    pending_card_json: None | str | Unset = UNSET
    card_fetched_utc: datetime.datetime | None | Unset = UNSET
    card_refresh_utc: datetime.datetime | None | Unset = UNSET
    announced_by_peer_id: None | str | Unset = UNSET
    announcement_expires_utc: datetime.datetime | None | Unset = UNSET
    accepted_utc: datetime.datetime | None | Unset = UNSET
    last_error: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        protocol = self.protocol.value

        endpoint = self.endpoint

        state = self.state.value

        card_signed = self.card_signed

        card_verified = self.card_verified

        pending_card_verified = self.pending_card_verified

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        mcp_tool: None | str | Unset
        if isinstance(self.mcp_tool, Unset):
            mcp_tool = UNSET
        else:
            mcp_tool = self.mcp_tool

        credential_secret_id: None | str | Unset
        if isinstance(self.credential_secret_id, Unset):
            credential_secret_id = UNSET
        else:
            credential_secret_id = self.credential_secret_id

        card_json: None | str | Unset
        if isinstance(self.card_json, Unset):
            card_json = UNSET
        else:
            card_json = self.card_json

        card_e_tag: None | str | Unset
        if isinstance(self.card_e_tag, Unset):
            card_e_tag = UNSET
        else:
            card_e_tag = self.card_e_tag

        card_note: None | str | Unset
        if isinstance(self.card_note, Unset):
            card_note = UNSET
        else:
            card_note = self.card_note

        pending_card_json: None | str | Unset
        if isinstance(self.pending_card_json, Unset):
            pending_card_json = UNSET
        else:
            pending_card_json = self.pending_card_json

        card_fetched_utc: None | str | Unset
        if isinstance(self.card_fetched_utc, Unset):
            card_fetched_utc = UNSET
        elif isinstance(self.card_fetched_utc, datetime.datetime):
            card_fetched_utc = utc_text(self.card_fetched_utc)
        else:
            card_fetched_utc = self.card_fetched_utc

        card_refresh_utc: None | str | Unset
        if isinstance(self.card_refresh_utc, Unset):
            card_refresh_utc = UNSET
        elif isinstance(self.card_refresh_utc, datetime.datetime):
            card_refresh_utc = utc_text(self.card_refresh_utc)
        else:
            card_refresh_utc = self.card_refresh_utc

        announced_by_peer_id: None | str | Unset
        if isinstance(self.announced_by_peer_id, Unset):
            announced_by_peer_id = UNSET
        else:
            announced_by_peer_id = self.announced_by_peer_id

        announcement_expires_utc: None | str | Unset
        if isinstance(self.announcement_expires_utc, Unset):
            announcement_expires_utc = UNSET
        elif isinstance(self.announcement_expires_utc, datetime.datetime):
            announcement_expires_utc = utc_text(self.announcement_expires_utc)
        else:
            announcement_expires_utc = self.announcement_expires_utc

        accepted_utc: None | str | Unset
        if isinstance(self.accepted_utc, Unset):
            accepted_utc = UNSET
        elif isinstance(self.accepted_utc, datetime.datetime):
            accepted_utc = utc_text(self.accepted_utc)
        else:
            accepted_utc = self.accepted_utc

        last_error: None | str | Unset
        if isinstance(self.last_error, Unset):
            last_error = UNSET
        else:
            last_error = self.last_error

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Protocol": protocol,
                "Endpoint": endpoint,
                "State": state,
                "CardSigned": card_signed,
                "CardVerified": card_verified,
                "PendingCardVerified": pending_card_verified,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if mcp_tool is not UNSET:
            field_dict["McpTool"] = mcp_tool
        if credential_secret_id is not UNSET:
            field_dict["CredentialSecretId"] = credential_secret_id
        if card_json is not UNSET:
            field_dict["CardJson"] = card_json
        if card_e_tag is not UNSET:
            field_dict["CardETag"] = card_e_tag
        if card_note is not UNSET:
            field_dict["CardNote"] = card_note
        if pending_card_json is not UNSET:
            field_dict["PendingCardJson"] = pending_card_json
        if card_fetched_utc is not UNSET:
            field_dict["CardFetchedUtc"] = card_fetched_utc
        if card_refresh_utc is not UNSET:
            field_dict["CardRefreshUtc"] = card_refresh_utc
        if announced_by_peer_id is not UNSET:
            field_dict["AnnouncedByPeerId"] = announced_by_peer_id
        if announcement_expires_utc is not UNSET:
            field_dict["AnnouncementExpiresUtc"] = announcement_expires_utc
        if accepted_utc is not UNSET:
            field_dict["AcceptedUtc"] = accepted_utc
        if last_error is not UNSET:
            field_dict["LastError"] = last_error

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        protocol = RemoteProtocolEnum(d.pop("Protocol"))

        endpoint = d.pop("Endpoint")

        state = RemoteAgentStateEnum(d.pop("State"))

        card_signed = d.pop("CardSigned")

        card_verified = d.pop("CardVerified")

        pending_card_verified = d.pop("PendingCardVerified")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_mcp_tool(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mcp_tool = _parse_mcp_tool(d.pop("McpTool", UNSET))

        def _parse_credential_secret_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        credential_secret_id = _parse_credential_secret_id(d.pop("CredentialSecretId", UNSET))

        def _parse_card_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        card_json = _parse_card_json(d.pop("CardJson", UNSET))

        def _parse_card_e_tag(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        card_e_tag = _parse_card_e_tag(d.pop("CardETag", UNSET))

        def _parse_card_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        card_note = _parse_card_note(d.pop("CardNote", UNSET))

        def _parse_pending_card_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pending_card_json = _parse_pending_card_json(d.pop("PendingCardJson", UNSET))

        def _parse_card_fetched_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                card_fetched_utc_type_0 = datetime.datetime.fromisoformat(data)

                return card_fetched_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        card_fetched_utc = _parse_card_fetched_utc(d.pop("CardFetchedUtc", UNSET))

        def _parse_card_refresh_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                card_refresh_utc_type_0 = datetime.datetime.fromisoformat(data)

                return card_refresh_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        card_refresh_utc = _parse_card_refresh_utc(d.pop("CardRefreshUtc", UNSET))

        def _parse_announced_by_peer_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        announced_by_peer_id = _parse_announced_by_peer_id(d.pop("AnnouncedByPeerId", UNSET))

        def _parse_announcement_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                announcement_expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return announcement_expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        announcement_expires_utc = _parse_announcement_expires_utc(d.pop("AnnouncementExpiresUtc", UNSET))

        def _parse_accepted_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                accepted_utc_type_0 = datetime.datetime.fromisoformat(data)

                return accepted_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        accepted_utc = _parse_accepted_utc(d.pop("AcceptedUtc", UNSET))

        def _parse_last_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_error = _parse_last_error(d.pop("LastError", UNSET))

        remote_agent = cls(
            employee_id=employee_id,
            protocol=protocol,
            endpoint=endpoint,
            state=state,
            card_signed=card_signed,
            card_verified=card_verified,
            pending_card_verified=pending_card_verified,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            mcp_tool=mcp_tool,
            credential_secret_id=credential_secret_id,
            card_json=card_json,
            card_e_tag=card_e_tag,
            card_note=card_note,
            pending_card_json=pending_card_json,
            card_fetched_utc=card_fetched_utc,
            card_refresh_utc=card_refresh_utc,
            announced_by_peer_id=announced_by_peer_id,
            announcement_expires_utc=announcement_expires_utc,
            accepted_utc=accepted_utc,
            last_error=last_error,
        )

        remote_agent.additional_properties = d
        return remote_agent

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
