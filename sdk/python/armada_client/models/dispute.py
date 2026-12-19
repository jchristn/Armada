from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.dispute_decision_enum import DisputeDecisionEnum
from ..models.dispute_state_enum import DisputeStateEnum
from ..models.duty_enum import DutyEnum
from ..models.escalation_level_enum import EscalationLevelEnum
from ..models.work_trigger_kind_enum import WorkTriggerKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.dispute_position import DisputePosition


T = TypeVar("T", bound="Dispute")

_WIRE_NAMES = camel_names(
    "Id",
    "State",
    "Subject",
    "Blocking",
    "Author",
    "Addressee",
    "Level",
    "HeldSinceUtc",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "HolderEmployeeId",
    "MissionId",
    "VoyageId",
    "UserId",
    "FindingKey",
    "Decision",
    "DecisionReason",
    "DecidedByEmployeeId",
    "DecidedByUserId",
    "DecidedUtc",
    "EmployeeId",
    "RevisionId",
    "ExecutiveId",
    "LineageId",
    "ObjectiveId",
    "Duty",
    "TriggerKind",
    "LoginId",
)


@_attrs_define
class Dispute:
    """
    Attributes:
        id (str):
        state (DisputeStateEnum):
        subject (str):
        blocking (bool):
        author (DisputePosition):
        addressee (DisputePosition):
        level (EscalationLevelEnum):
        held_since_utc (datetime.datetime):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        holder_employee_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        user_id (None | str | Unset):
        finding_key (None | str | Unset):
        decision (DisputeDecisionEnum | None | Unset):
        decision_reason (None | str | Unset):
        decided_by_employee_id (None | str | Unset):
        decided_by_user_id (None | str | Unset):
        decided_utc (datetime.datetime | None | Unset):
        employee_id (None | str | Unset):
        revision_id (None | str | Unset):
        executive_id (None | str | Unset):
        lineage_id (None | str | Unset):
        objective_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        trigger_kind (None | Unset | WorkTriggerKindEnum):
        login_id (None | str | Unset):
    """

    id: str
    state: DisputeStateEnum
    subject: str
    blocking: bool
    author: DisputePosition
    addressee: DisputePosition
    level: EscalationLevelEnum
    held_since_utc: datetime.datetime
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    holder_employee_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    finding_key: None | str | Unset = UNSET
    decision: DisputeDecisionEnum | None | Unset = UNSET
    decision_reason: None | str | Unset = UNSET
    decided_by_employee_id: None | str | Unset = UNSET
    decided_by_user_id: None | str | Unset = UNSET
    decided_utc: datetime.datetime | None | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    trigger_kind: None | Unset | WorkTriggerKindEnum = UNSET
    login_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        state = self.state.value

        subject = self.subject

        blocking = self.blocking

        author = self.author.to_dict()

        addressee = self.addressee.to_dict()

        level = self.level.value

        held_since_utc = utc_text(self.held_since_utc)

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        holder_employee_id: None | str | Unset
        if isinstance(self.holder_employee_id, Unset):
            holder_employee_id = UNSET
        else:
            holder_employee_id = self.holder_employee_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        finding_key: None | str | Unset
        if isinstance(self.finding_key, Unset):
            finding_key = UNSET
        else:
            finding_key = self.finding_key

        decision: None | str | Unset
        if isinstance(self.decision, Unset):
            decision = UNSET
        elif isinstance(self.decision, DisputeDecisionEnum):
            decision = self.decision.value
        else:
            decision = self.decision

        decision_reason: None | str | Unset
        if isinstance(self.decision_reason, Unset):
            decision_reason = UNSET
        else:
            decision_reason = self.decision_reason

        decided_by_employee_id: None | str | Unset
        if isinstance(self.decided_by_employee_id, Unset):
            decided_by_employee_id = UNSET
        else:
            decided_by_employee_id = self.decided_by_employee_id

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

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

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

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        trigger_kind: None | str | Unset
        if isinstance(self.trigger_kind, Unset):
            trigger_kind = UNSET
        elif isinstance(self.trigger_kind, WorkTriggerKindEnum):
            trigger_kind = self.trigger_kind.value
        else:
            trigger_kind = self.trigger_kind

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "State": state,
                "Subject": subject,
                "Blocking": blocking,
                "Author": author,
                "Addressee": addressee,
                "Level": level,
                "HeldSinceUtc": held_since_utc,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if holder_employee_id is not UNSET:
            field_dict["HolderEmployeeId"] = holder_employee_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if finding_key is not UNSET:
            field_dict["FindingKey"] = finding_key
        if decision is not UNSET:
            field_dict["Decision"] = decision
        if decision_reason is not UNSET:
            field_dict["DecisionReason"] = decision_reason
        if decided_by_employee_id is not UNSET:
            field_dict["DecidedByEmployeeId"] = decided_by_employee_id
        if decided_by_user_id is not UNSET:
            field_dict["DecidedByUserId"] = decided_by_user_id
        if decided_utc is not UNSET:
            field_dict["DecidedUtc"] = decided_utc
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if trigger_kind is not UNSET:
            field_dict["TriggerKind"] = trigger_kind
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.dispute_position import DisputePosition  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        state = DisputeStateEnum(d.pop("State"))

        subject = d.pop("Subject")

        blocking = d.pop("Blocking")

        author = DisputePosition.from_dict(d.pop("Author"))

        addressee = DisputePosition.from_dict(d.pop("Addressee"))

        level = EscalationLevelEnum(d.pop("Level"))

        held_since_utc = datetime.datetime.fromisoformat(d.pop("HeldSinceUtc"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_holder_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        holder_employee_id = _parse_holder_employee_id(d.pop("HolderEmployeeId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_finding_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        finding_key = _parse_finding_key(d.pop("FindingKey", UNSET))

        def _parse_decision(data: object) -> DisputeDecisionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                decision_type_0 = DisputeDecisionEnum(data)

                return decision_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DisputeDecisionEnum | None | Unset, data)

        decision = _parse_decision(d.pop("Decision", UNSET))

        def _parse_decision_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        decision_reason = _parse_decision_reason(d.pop("DecisionReason", UNSET))

        def _parse_decided_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        decided_by_employee_id = _parse_decided_by_employee_id(d.pop("DecidedByEmployeeId", UNSET))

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

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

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

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_trigger_kind(data: object) -> None | Unset | WorkTriggerKindEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                trigger_kind_type_0 = WorkTriggerKindEnum(data)

                return trigger_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkTriggerKindEnum, data)

        trigger_kind = _parse_trigger_kind(d.pop("TriggerKind", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        dispute = cls(
            id=id,
            state=state,
            subject=subject,
            blocking=blocking,
            author=author,
            addressee=addressee,
            level=level,
            held_since_utc=held_since_utc,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            holder_employee_id=holder_employee_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            user_id=user_id,
            finding_key=finding_key,
            decision=decision,
            decision_reason=decision_reason,
            decided_by_employee_id=decided_by_employee_id,
            decided_by_user_id=decided_by_user_id,
            decided_utc=decided_utc,
            employee_id=employee_id,
            revision_id=revision_id,
            executive_id=executive_id,
            lineage_id=lineage_id,
            objective_id=objective_id,
            duty=duty,
            trigger_kind=trigger_kind,
            login_id=login_id,
        )

        dispute.additional_properties = d
        return dispute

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
