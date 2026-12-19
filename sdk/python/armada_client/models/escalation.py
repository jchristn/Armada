from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.escalation_level_enum import EscalationLevelEnum
from ..models.escalation_severity_enum import EscalationSeverityEnum
from ..models.escalation_state_enum import EscalationStateEnum
from ..models.work_trigger_kind_enum import WorkTriggerKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.escalation_option import EscalationOption


T = TypeVar("T", bound="Escalation")

_WIRE_NAMES = camel_names(
    "Id",
    "State",
    "Question",
    "Options",
    "Severity",
    "Blocking",
    "Level",
    "HeldSinceUtc",
    "QuestionKey",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "Context",
    "Recommendation",
    "Language",
    "HolderEmployeeId",
    "MissionId",
    "VoyageId",
    "ConversationId",
    "TurnId",
    "UserId",
    "AnswerOption",
    "AnswerText",
    "AnsweredByEmployeeId",
    "AnsweredByUserId",
    "AnsweredUtc",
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
class Escalation:
    """
    Attributes:
        id (str):
        state (EscalationStateEnum):
        question (str):
        options (list[EscalationOption]):
        severity (EscalationSeverityEnum):
        blocking (bool):
        level (EscalationLevelEnum):
        held_since_utc (datetime.datetime):
        question_key (str):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        context (None | str | Unset):
        recommendation (int | None | Unset):
        language (None | str | Unset):
        holder_employee_id (None | str | Unset):
        mission_id (None | str | Unset):
        voyage_id (None | str | Unset):
        conversation_id (None | str | Unset):
        turn_id (None | str | Unset):
        user_id (None | str | Unset):
        answer_option (int | None | Unset):
        answer_text (None | str | Unset):
        answered_by_employee_id (None | str | Unset):
        answered_by_user_id (None | str | Unset):
        answered_utc (datetime.datetime | None | Unset):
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
    state: EscalationStateEnum
    question: str
    options: list[EscalationOption]
    severity: EscalationSeverityEnum
    blocking: bool
    level: EscalationLevelEnum
    held_since_utc: datetime.datetime
    question_key: str
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    context: None | str | Unset = UNSET
    recommendation: int | None | Unset = UNSET
    language: None | str | Unset = UNSET
    holder_employee_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    conversation_id: None | str | Unset = UNSET
    turn_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    answer_option: int | None | Unset = UNSET
    answer_text: None | str | Unset = UNSET
    answered_by_employee_id: None | str | Unset = UNSET
    answered_by_user_id: None | str | Unset = UNSET
    answered_utc: datetime.datetime | None | Unset = UNSET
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

        question = self.question

        options = []
        for options_item_data in self.options:
            options_item = options_item_data.to_dict()
            options.append(options_item)

        severity = self.severity.value

        blocking = self.blocking

        level = self.level.value

        held_since_utc = utc_text(self.held_since_utc)

        question_key = self.question_key

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        context: None | str | Unset
        if isinstance(self.context, Unset):
            context = UNSET
        else:
            context = self.context

        recommendation: int | None | Unset
        if isinstance(self.recommendation, Unset):
            recommendation = UNSET
        else:
            recommendation = self.recommendation

        language: None | str | Unset
        if isinstance(self.language, Unset):
            language = UNSET
        else:
            language = self.language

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

        conversation_id: None | str | Unset
        if isinstance(self.conversation_id, Unset):
            conversation_id = UNSET
        else:
            conversation_id = self.conversation_id

        turn_id: None | str | Unset
        if isinstance(self.turn_id, Unset):
            turn_id = UNSET
        else:
            turn_id = self.turn_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        answer_option: int | None | Unset
        if isinstance(self.answer_option, Unset):
            answer_option = UNSET
        else:
            answer_option = self.answer_option

        answer_text: None | str | Unset
        if isinstance(self.answer_text, Unset):
            answer_text = UNSET
        else:
            answer_text = self.answer_text

        answered_by_employee_id: None | str | Unset
        if isinstance(self.answered_by_employee_id, Unset):
            answered_by_employee_id = UNSET
        else:
            answered_by_employee_id = self.answered_by_employee_id

        answered_by_user_id: None | str | Unset
        if isinstance(self.answered_by_user_id, Unset):
            answered_by_user_id = UNSET
        else:
            answered_by_user_id = self.answered_by_user_id

        answered_utc: None | str | Unset
        if isinstance(self.answered_utc, Unset):
            answered_utc = UNSET
        elif isinstance(self.answered_utc, datetime.datetime):
            answered_utc = utc_text(self.answered_utc)
        else:
            answered_utc = self.answered_utc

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
                "Question": question,
                "Options": options,
                "Severity": severity,
                "Blocking": blocking,
                "Level": level,
                "HeldSinceUtc": held_since_utc,
                "QuestionKey": question_key,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if context is not UNSET:
            field_dict["Context"] = context
        if recommendation is not UNSET:
            field_dict["Recommendation"] = recommendation
        if language is not UNSET:
            field_dict["Language"] = language
        if holder_employee_id is not UNSET:
            field_dict["HolderEmployeeId"] = holder_employee_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if conversation_id is not UNSET:
            field_dict["ConversationId"] = conversation_id
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if answer_option is not UNSET:
            field_dict["AnswerOption"] = answer_option
        if answer_text is not UNSET:
            field_dict["AnswerText"] = answer_text
        if answered_by_employee_id is not UNSET:
            field_dict["AnsweredByEmployeeId"] = answered_by_employee_id
        if answered_by_user_id is not UNSET:
            field_dict["AnsweredByUserId"] = answered_by_user_id
        if answered_utc is not UNSET:
            field_dict["AnsweredUtc"] = answered_utc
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
        from ..models.escalation_option import EscalationOption  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        state = EscalationStateEnum(d.pop("State"))

        question = d.pop("Question")

        options = []
        _options = d.pop("Options")
        for options_item_data in _options:
            options_item = EscalationOption.from_dict(options_item_data)

            options.append(options_item)

        severity = EscalationSeverityEnum(d.pop("Severity"))

        blocking = d.pop("Blocking")

        level = EscalationLevelEnum(d.pop("Level"))

        held_since_utc = datetime.datetime.fromisoformat(d.pop("HeldSinceUtc"))

        question_key = d.pop("QuestionKey")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_context(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        context = _parse_context(d.pop("Context", UNSET))

        def _parse_recommendation(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        recommendation = _parse_recommendation(d.pop("Recommendation", UNSET))

        def _parse_language(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        language = _parse_language(d.pop("Language", UNSET))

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

        def _parse_conversation_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        conversation_id = _parse_conversation_id(d.pop("ConversationId", UNSET))

        def _parse_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        turn_id = _parse_turn_id(d.pop("TurnId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_answer_option(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        answer_option = _parse_answer_option(d.pop("AnswerOption", UNSET))

        def _parse_answer_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        answer_text = _parse_answer_text(d.pop("AnswerText", UNSET))

        def _parse_answered_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        answered_by_employee_id = _parse_answered_by_employee_id(d.pop("AnsweredByEmployeeId", UNSET))

        def _parse_answered_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        answered_by_user_id = _parse_answered_by_user_id(d.pop("AnsweredByUserId", UNSET))

        def _parse_answered_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                answered_utc_type_0 = datetime.datetime.fromisoformat(data)

                return answered_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        answered_utc = _parse_answered_utc(d.pop("AnsweredUtc", UNSET))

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

        escalation = cls(
            id=id,
            state=state,
            question=question,
            options=options,
            severity=severity,
            blocking=blocking,
            level=level,
            held_since_utc=held_since_utc,
            question_key=question_key,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            context=context,
            recommendation=recommendation,
            language=language,
            holder_employee_id=holder_employee_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            conversation_id=conversation_id,
            turn_id=turn_id,
            user_id=user_id,
            answer_option=answer_option,
            answer_text=answer_text,
            answered_by_employee_id=answered_by_employee_id,
            answered_by_user_id=answered_by_user_id,
            answered_utc=answered_utc,
            employee_id=employee_id,
            revision_id=revision_id,
            executive_id=executive_id,
            lineage_id=lineage_id,
            objective_id=objective_id,
            duty=duty,
            trigger_kind=trigger_kind,
            login_id=login_id,
        )

        escalation.additional_properties = d
        return escalation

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
