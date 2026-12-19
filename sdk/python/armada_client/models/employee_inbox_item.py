from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.inbox_item_kind_enum import InboxItemKindEnum
from ..models.inbox_item_outcome_enum import InboxItemOutcomeEnum
from ..models.inbox_item_state_enum import InboxItemStateEnum
from ..models.inbox_urgency_enum import InboxUrgencyEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="EmployeeInboxItem")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Kind",
    "State",
    "Urgency",
    "ShowThinking",
    "DeliveryCount",
    "CreatedUtc",
    "LastUpdateUtc",
    "EmployeeId",
    "Outcome",
    "ConversationId",
    "MessageId",
    "SenderUserId",
    "SenderEmployeeId",
    "LineageId",
    "TrackedWorkId",
    "ExpiresUtc",
    "RedeliverUtc",
    "SubjectId",
    "ForwardedFromEmployeeId",
    "Body",
    "AfterSequence",
    "DedupeKey",
    "TurnId",
    "DeliveredUtc",
    "DoneUtc",
)


@_attrs_define
class EmployeeInboxItem:
    """
    Attributes:
        id (str):
        tenant_id (str):
        kind (InboxItemKindEnum):
        state (InboxItemStateEnum):
        urgency (InboxUrgencyEnum):
        show_thinking (bool):
        delivery_count (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        employee_id (None | str | Unset):
        outcome (InboxItemOutcomeEnum | None | Unset):
        conversation_id (None | str | Unset):
        message_id (None | str | Unset):
        sender_user_id (None | str | Unset):
        sender_employee_id (None | str | Unset):
        lineage_id (None | str | Unset):
        tracked_work_id (None | str | Unset):
        expires_utc (datetime.datetime | None | Unset):
        redeliver_utc (datetime.datetime | None | Unset):
        subject_id (None | str | Unset):
        forwarded_from_employee_id (None | str | Unset):
        body (None | str | Unset):
        after_sequence (int | None | Unset):
        dedupe_key (None | str | Unset):
        turn_id (None | str | Unset):
        delivered_utc (datetime.datetime | None | Unset):
        done_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    kind: InboxItemKindEnum
    state: InboxItemStateEnum
    urgency: InboxUrgencyEnum
    show_thinking: bool
    delivery_count: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    employee_id: None | str | Unset = UNSET
    outcome: InboxItemOutcomeEnum | None | Unset = UNSET
    conversation_id: None | str | Unset = UNSET
    message_id: None | str | Unset = UNSET
    sender_user_id: None | str | Unset = UNSET
    sender_employee_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    tracked_work_id: None | str | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    redeliver_utc: datetime.datetime | None | Unset = UNSET
    subject_id: None | str | Unset = UNSET
    forwarded_from_employee_id: None | str | Unset = UNSET
    body: None | str | Unset = UNSET
    after_sequence: int | None | Unset = UNSET
    dedupe_key: None | str | Unset = UNSET
    turn_id: None | str | Unset = UNSET
    delivered_utc: datetime.datetime | None | Unset = UNSET
    done_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        kind = self.kind.value

        state = self.state.value

        urgency = self.urgency.value

        show_thinking = self.show_thinking

        delivery_count = self.delivery_count

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        outcome: None | str | Unset
        if isinstance(self.outcome, Unset):
            outcome = UNSET
        elif isinstance(self.outcome, InboxItemOutcomeEnum):
            outcome = self.outcome.value
        else:
            outcome = self.outcome

        conversation_id: None | str | Unset
        if isinstance(self.conversation_id, Unset):
            conversation_id = UNSET
        else:
            conversation_id = self.conversation_id

        message_id: None | str | Unset
        if isinstance(self.message_id, Unset):
            message_id = UNSET
        else:
            message_id = self.message_id

        sender_user_id: None | str | Unset
        if isinstance(self.sender_user_id, Unset):
            sender_user_id = UNSET
        else:
            sender_user_id = self.sender_user_id

        sender_employee_id: None | str | Unset
        if isinstance(self.sender_employee_id, Unset):
            sender_employee_id = UNSET
        else:
            sender_employee_id = self.sender_employee_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        tracked_work_id: None | str | Unset
        if isinstance(self.tracked_work_id, Unset):
            tracked_work_id = UNSET
        else:
            tracked_work_id = self.tracked_work_id

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        redeliver_utc: None | str | Unset
        if isinstance(self.redeliver_utc, Unset):
            redeliver_utc = UNSET
        elif isinstance(self.redeliver_utc, datetime.datetime):
            redeliver_utc = utc_text(self.redeliver_utc)
        else:
            redeliver_utc = self.redeliver_utc

        subject_id: None | str | Unset
        if isinstance(self.subject_id, Unset):
            subject_id = UNSET
        else:
            subject_id = self.subject_id

        forwarded_from_employee_id: None | str | Unset
        if isinstance(self.forwarded_from_employee_id, Unset):
            forwarded_from_employee_id = UNSET
        else:
            forwarded_from_employee_id = self.forwarded_from_employee_id

        body: None | str | Unset
        if isinstance(self.body, Unset):
            body = UNSET
        else:
            body = self.body

        after_sequence: int | None | Unset
        if isinstance(self.after_sequence, Unset):
            after_sequence = UNSET
        else:
            after_sequence = self.after_sequence

        dedupe_key: None | str | Unset
        if isinstance(self.dedupe_key, Unset):
            dedupe_key = UNSET
        else:
            dedupe_key = self.dedupe_key

        turn_id: None | str | Unset
        if isinstance(self.turn_id, Unset):
            turn_id = UNSET
        else:
            turn_id = self.turn_id

        delivered_utc: None | str | Unset
        if isinstance(self.delivered_utc, Unset):
            delivered_utc = UNSET
        elif isinstance(self.delivered_utc, datetime.datetime):
            delivered_utc = utc_text(self.delivered_utc)
        else:
            delivered_utc = self.delivered_utc

        done_utc: None | str | Unset
        if isinstance(self.done_utc, Unset):
            done_utc = UNSET
        elif isinstance(self.done_utc, datetime.datetime):
            done_utc = utc_text(self.done_utc)
        else:
            done_utc = self.done_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Kind": kind,
                "State": state,
                "Urgency": urgency,
                "ShowThinking": show_thinking,
                "DeliveryCount": delivery_count,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if outcome is not UNSET:
            field_dict["Outcome"] = outcome
        if conversation_id is not UNSET:
            field_dict["ConversationId"] = conversation_id
        if message_id is not UNSET:
            field_dict["MessageId"] = message_id
        if sender_user_id is not UNSET:
            field_dict["SenderUserId"] = sender_user_id
        if sender_employee_id is not UNSET:
            field_dict["SenderEmployeeId"] = sender_employee_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if tracked_work_id is not UNSET:
            field_dict["TrackedWorkId"] = tracked_work_id
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if redeliver_utc is not UNSET:
            field_dict["RedeliverUtc"] = redeliver_utc
        if subject_id is not UNSET:
            field_dict["SubjectId"] = subject_id
        if forwarded_from_employee_id is not UNSET:
            field_dict["ForwardedFromEmployeeId"] = forwarded_from_employee_id
        if body is not UNSET:
            field_dict["Body"] = body
        if after_sequence is not UNSET:
            field_dict["AfterSequence"] = after_sequence
        if dedupe_key is not UNSET:
            field_dict["DedupeKey"] = dedupe_key
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if delivered_utc is not UNSET:
            field_dict["DeliveredUtc"] = delivered_utc
        if done_utc is not UNSET:
            field_dict["DoneUtc"] = done_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        kind = InboxItemKindEnum(d.pop("Kind"))

        state = InboxItemStateEnum(d.pop("State"))

        urgency = InboxUrgencyEnum(d.pop("Urgency"))

        show_thinking = d.pop("ShowThinking")

        delivery_count = d.pop("DeliveryCount")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_outcome(data: object) -> InboxItemOutcomeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                outcome_type_0 = InboxItemOutcomeEnum(data)

                return outcome_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(InboxItemOutcomeEnum | None | Unset, data)

        outcome = _parse_outcome(d.pop("Outcome", UNSET))

        def _parse_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        conversation_id = _parse_conversation_id(d.pop("ConversationId", UNSET))

        def _parse_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_id = _parse_message_id(d.pop("MessageId", UNSET))

        def _parse_sender_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        sender_user_id = _parse_sender_user_id(d.pop("SenderUserId", UNSET))

        def _parse_sender_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        sender_employee_id = _parse_sender_employee_id(d.pop("SenderEmployeeId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_tracked_work_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tracked_work_id = _parse_tracked_work_id(d.pop("TrackedWorkId", UNSET))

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

        def _parse_redeliver_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                redeliver_utc_type_0 = datetime.datetime.fromisoformat(data)

                return redeliver_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        redeliver_utc = _parse_redeliver_utc(d.pop("RedeliverUtc", UNSET))

        def _parse_subject_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject_id = _parse_subject_id(d.pop("SubjectId", UNSET))

        def _parse_forwarded_from_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        forwarded_from_employee_id = _parse_forwarded_from_employee_id(d.pop("ForwardedFromEmployeeId", UNSET))

        def _parse_body(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        body = _parse_body(d.pop("Body", UNSET))

        def _parse_after_sequence(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        after_sequence = _parse_after_sequence(d.pop("AfterSequence", UNSET))

        def _parse_dedupe_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dedupe_key = _parse_dedupe_key(d.pop("DedupeKey", UNSET))

        def _parse_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        turn_id = _parse_turn_id(d.pop("TurnId", UNSET))

        def _parse_delivered_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                delivered_utc_type_0 = datetime.datetime.fromisoformat(data)

                return delivered_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        delivered_utc = _parse_delivered_utc(d.pop("DeliveredUtc", UNSET))

        def _parse_done_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                done_utc_type_0 = datetime.datetime.fromisoformat(data)

                return done_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        done_utc = _parse_done_utc(d.pop("DoneUtc", UNSET))

        employee_inbox_item = cls(
            id=id,
            tenant_id=tenant_id,
            kind=kind,
            state=state,
            urgency=urgency,
            show_thinking=show_thinking,
            delivery_count=delivery_count,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            employee_id=employee_id,
            outcome=outcome,
            conversation_id=conversation_id,
            message_id=message_id,
            sender_user_id=sender_user_id,
            sender_employee_id=sender_employee_id,
            lineage_id=lineage_id,
            tracked_work_id=tracked_work_id,
            expires_utc=expires_utc,
            redeliver_utc=redeliver_utc,
            subject_id=subject_id,
            forwarded_from_employee_id=forwarded_from_employee_id,
            body=body,
            after_sequence=after_sequence,
            dedupe_key=dedupe_key,
            turn_id=turn_id,
            delivered_utc=delivered_utc,
            done_utc=done_utc,
        )

        employee_inbox_item.additional_properties = d
        return employee_inbox_item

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
