from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.outward_post_kind_enum import OutwardPostKindEnum
from ..models.outward_post_state_enum import OutwardPostStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="OutwardPost")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Kind",
    "Channel",
    "Target",
    "Text",
    "TextHash",
    "Redacted",
    "State",
    "AfterUntrusted",
    "CreatedUtc",
    "VesselId",
    "ReleaseId",
    "Url",
    "Message",
    "EmployeeId",
    "EmployeeName",
    "RevisionId",
    "ExecutiveId",
    "UserId",
    "MissionId",
    "ConversationId",
    "LineageId",
    "CompletedUtc",
)


@_attrs_define
class OutwardPost:
    """
    Attributes:
        id (str):
        tenant_id (str):
        kind (OutwardPostKindEnum):
        channel (str):
        target (str):
        text (str):
        text_hash (str):
        redacted (bool):
        state (OutwardPostStateEnum):
        after_untrusted (bool):
        created_utc (datetime.datetime):
        vessel_id (None | str | Unset):
        release_id (None | str | Unset):
        url (None | str | Unset):
        message (None | str | Unset):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
        revision_id (None | str | Unset):
        executive_id (None | str | Unset):
        user_id (None | str | Unset):
        mission_id (None | str | Unset):
        conversation_id (None | str | Unset):
        lineage_id (None | str | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    kind: OutwardPostKindEnum
    channel: str
    target: str
    text: str
    text_hash: str
    redacted: bool
    state: OutwardPostStateEnum
    after_untrusted: bool
    created_utc: datetime.datetime
    vessel_id: None | str | Unset = UNSET
    release_id: None | str | Unset = UNSET
    url: None | str | Unset = UNSET
    message: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    conversation_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        kind = self.kind.value

        channel = self.channel

        target = self.target

        text = self.text

        text_hash = self.text_hash

        redacted = self.redacted

        state = self.state.value

        after_untrusted = self.after_untrusted

        created_utc = utc_text(self.created_utc)

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        release_id: None | str | Unset
        if isinstance(self.release_id, Unset):
            release_id = UNSET
        else:
            release_id = self.release_id

        url: None | str | Unset
        if isinstance(self.url, Unset):
            url = UNSET
        else:
            url = self.url

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        revision_id: None | str | Unset
        if isinstance(self.revision_id, Unset):
            revision_id = UNSET
        else:
            revision_id = self.revision_id

        executive_id: None | str | Unset
        if isinstance(self.executive_id, Unset):
            executive_id = UNSET
        else:
            executive_id = self.executive_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        conversation_id: None | str | Unset
        if isinstance(self.conversation_id, Unset):
            conversation_id = UNSET
        else:
            conversation_id = self.conversation_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Kind": kind,
                "Channel": channel,
                "Target": target,
                "Text": text,
                "TextHash": text_hash,
                "Redacted": redacted,
                "State": state,
                "AfterUntrusted": after_untrusted,
                "CreatedUtc": created_utc,
            }
        )
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if release_id is not UNSET:
            field_dict["ReleaseId"] = release_id
        if url is not UNSET:
            field_dict["Url"] = url
        if message is not UNSET:
            field_dict["Message"] = message
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if conversation_id is not UNSET:
            field_dict["ConversationId"] = conversation_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        kind = OutwardPostKindEnum(d.pop("Kind"))

        channel = d.pop("Channel")

        target = d.pop("Target")

        text = d.pop("Text")

        text_hash = d.pop("TextHash")

        redacted = d.pop("Redacted")

        state = OutwardPostStateEnum(d.pop("State"))

        after_untrusted = d.pop("AfterUntrusted")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_release_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_id = _parse_release_id(d.pop("ReleaseId", UNSET))

        def _parse_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        url = _parse_url(d.pop("Url", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revision_id = _parse_revision_id(d.pop("RevisionId", UNSET))

        def _parse_executive_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive_id = _parse_executive_id(d.pop("ExecutiveId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        conversation_id = _parse_conversation_id(d.pop("ConversationId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        outward_post = cls(
            id=id,
            tenant_id=tenant_id,
            kind=kind,
            channel=channel,
            target=target,
            text=text,
            text_hash=text_hash,
            redacted=redacted,
            state=state,
            after_untrusted=after_untrusted,
            created_utc=created_utc,
            vessel_id=vessel_id,
            release_id=release_id,
            url=url,
            message=message,
            employee_id=employee_id,
            employee_name=employee_name,
            revision_id=revision_id,
            executive_id=executive_id,
            user_id=user_id,
            mission_id=mission_id,
            conversation_id=conversation_id,
            lineage_id=lineage_id,
            completed_utc=completed_utc,
        )

        outward_post.additional_properties = d
        return outward_post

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
