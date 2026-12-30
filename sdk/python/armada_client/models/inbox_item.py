from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.approval_timeout_decision_enum import ApprovalTimeoutDecisionEnum
from ..models.authority_kind_enum import AuthorityKindEnum
from ..models.inbox_severity_enum import InboxSeverityEnum
from ..models.inbox_tier_enum import InboxTierEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.cli_permission_request import CliPermissionRequest
    from ..models.conversation_question_set import ConversationQuestionSet
    from ..models.dispute import Dispute
    from ..models.escalation import Escalation
    from ..models.inbox_item_message_params_type_0 import InboxItemMessageParamsType0
    from ..models.model_alert import ModelAlert
    from ..models.registry_key_status import RegistryKeyStatus


T = TypeVar("T", bound="InboxItem")

_WIRE_NAMES = camel_names(
    "Kind",
    "Id",
    "Tier",
    "Options",
    "Severity",
    "Title",
    "Detail",
    "Href",
    "Waits",
    "WaitsKey",
    "GroupAnswer",
    "RegistryKey",
    "TitleKey",
    "MessageKey",
    "MessageParams",
    "EntityType",
    "EntityName",
    "EnvironmentName",
    "DeploymentTitle",
    "EntityId",
    "ExecutiveId",
    "CliPermission",
    "QuestionSet",
    "MissingKind",
    "ModelAlert",
    "WaitingSinceUtc",
    "ExpiresUtc",
    "ArgumentsBasis",
    "TimeoutDecision",
    "EmployeeId",
    "EmployeeName",
    "VesselId",
    "VesselName",
    "AskedBy",
    "Recommendation",
    "LineageId",
    "GroupKey",
    "Escalation",
    "Dispute",
)


@_attrs_define
class InboxItem:
    """
    Attributes:
        kind (str):
        id (str):
        tier (InboxTierEnum):
        options (list[str]):
        severity (InboxSeverityEnum):
        title (str):
        detail (str):
        href (str):
        waits (str):
        waits_key (str):
        group_answer (bool):
        registry_key (None | RegistryKeyStatus | Unset):
        title_key (None | str | Unset):
        message_key (None | str | Unset):
        message_params (InboxItemMessageParamsType0 | None | Unset):
        entity_type (None | str | Unset):
        entity_name (None | str | Unset):
        environment_name (None | str | Unset):
        deployment_title (None | str | Unset):
        entity_id (None | str | Unset):
        executive_id (None | str | Unset):
        cli_permission (CliPermissionRequest | None | Unset):
        question_set (ConversationQuestionSet | None | Unset):
        missing_kind (AuthorityKindEnum | None | Unset):
        model_alert (ModelAlert | None | Unset):
        waiting_since_utc (datetime.datetime | None | Unset):
        expires_utc (datetime.datetime | None | Unset):
        arguments_basis (None | str | Unset):
        timeout_decision (ApprovalTimeoutDecisionEnum | None | Unset):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
        vessel_id (None | str | Unset):
        vessel_name (None | str | Unset):
        asked_by (None | str | Unset):
        recommendation (None | str | Unset):
        lineage_id (None | str | Unset):
        group_key (None | str | Unset):
        escalation (Escalation | None | Unset):
        dispute (Dispute | None | Unset):
    """

    kind: str
    id: str
    tier: InboxTierEnum
    options: list[str]
    severity: InboxSeverityEnum
    title: str
    detail: str
    href: str
    waits: str
    waits_key: str
    group_answer: bool
    registry_key: None | RegistryKeyStatus | Unset = UNSET
    title_key: None | str | Unset = UNSET
    message_key: None | str | Unset = UNSET
    message_params: InboxItemMessageParamsType0 | None | Unset = UNSET
    entity_type: None | str | Unset = UNSET
    entity_name: None | str | Unset = UNSET
    environment_name: None | str | Unset = UNSET
    deployment_title: None | str | Unset = UNSET
    entity_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    cli_permission: CliPermissionRequest | None | Unset = UNSET
    question_set: ConversationQuestionSet | None | Unset = UNSET
    missing_kind: AuthorityKindEnum | None | Unset = UNSET
    model_alert: ModelAlert | None | Unset = UNSET
    waiting_since_utc: datetime.datetime | None | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    arguments_basis: None | str | Unset = UNSET
    timeout_decision: ApprovalTimeoutDecisionEnum | None | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    vessel_name: None | str | Unset = UNSET
    asked_by: None | str | Unset = UNSET
    recommendation: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    group_key: None | str | Unset = UNSET
    escalation: Escalation | None | Unset = UNSET
    dispute: Dispute | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.cli_permission_request import CliPermissionRequest  # noqa: PLC0415
        from ..models.conversation_question_set import ConversationQuestionSet  # noqa: PLC0415
        from ..models.dispute import Dispute  # noqa: PLC0415
        from ..models.escalation import Escalation  # noqa: PLC0415
        from ..models.inbox_item_message_params_type_0 import InboxItemMessageParamsType0  # noqa: PLC0415
        from ..models.model_alert import ModelAlert  # noqa: PLC0415
        from ..models.registry_key_status import RegistryKeyStatus  # noqa: PLC0415

        kind = self.kind

        id = self.id

        tier = self.tier.value

        options = self.options

        severity = self.severity.value

        title = self.title

        detail = self.detail

        href = self.href

        waits = self.waits

        waits_key = self.waits_key

        group_answer = self.group_answer

        registry_key: dict[str, Any] | None | Unset
        if isinstance(self.registry_key, Unset):
            registry_key = UNSET
        elif isinstance(self.registry_key, RegistryKeyStatus):
            registry_key = self.registry_key.to_dict()
        else:
            registry_key = self.registry_key

        title_key: None | str | Unset
        if isinstance(self.title_key, Unset):
            title_key = UNSET
        else:
            title_key = self.title_key

        message_key: None | str | Unset
        if isinstance(self.message_key, Unset):
            message_key = UNSET
        else:
            message_key = self.message_key

        message_params: dict[str, Any] | None | Unset
        if isinstance(self.message_params, Unset):
            message_params = UNSET
        elif isinstance(self.message_params, InboxItemMessageParamsType0):
            message_params = self.message_params.to_dict()
        else:
            message_params = self.message_params

        entity_type: None | str | Unset
        if isinstance(self.entity_type, Unset):
            entity_type = UNSET
        else:
            entity_type = self.entity_type

        entity_name: None | str | Unset
        if isinstance(self.entity_name, Unset):
            entity_name = UNSET
        else:
            entity_name = self.entity_name

        environment_name: None | str | Unset
        if isinstance(self.environment_name, Unset):
            environment_name = UNSET
        else:
            environment_name = self.environment_name

        deployment_title: None | str | Unset
        if isinstance(self.deployment_title, Unset):
            deployment_title = UNSET
        else:
            deployment_title = self.deployment_title

        entity_id: None | str | Unset
        if isinstance(self.entity_id, Unset):
            entity_id = UNSET
        else:
            entity_id = self.entity_id

        executive_id: None | str | Unset
        if isinstance(self.executive_id, Unset):
            executive_id = UNSET
        else:
            executive_id = self.executive_id

        cli_permission: dict[str, Any] | None | Unset
        if isinstance(self.cli_permission, Unset):
            cli_permission = UNSET
        elif isinstance(self.cli_permission, CliPermissionRequest):
            cli_permission = self.cli_permission.to_dict()
        else:
            cli_permission = self.cli_permission

        question_set: dict[str, Any] | None | Unset
        if isinstance(self.question_set, Unset):
            question_set = UNSET
        elif isinstance(self.question_set, ConversationQuestionSet):
            question_set = self.question_set.to_dict()
        else:
            question_set = self.question_set

        missing_kind: None | str | Unset
        if isinstance(self.missing_kind, Unset):
            missing_kind = UNSET
        elif isinstance(self.missing_kind, AuthorityKindEnum):
            missing_kind = self.missing_kind.value
        else:
            missing_kind = self.missing_kind

        model_alert: dict[str, Any] | None | Unset
        if isinstance(self.model_alert, Unset):
            model_alert = UNSET
        elif isinstance(self.model_alert, ModelAlert):
            model_alert = self.model_alert.to_dict()
        else:
            model_alert = self.model_alert

        waiting_since_utc: None | str | Unset
        if isinstance(self.waiting_since_utc, Unset):
            waiting_since_utc = UNSET
        elif isinstance(self.waiting_since_utc, datetime.datetime):
            waiting_since_utc = utc_text(self.waiting_since_utc)
        else:
            waiting_since_utc = self.waiting_since_utc

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        arguments_basis: None | str | Unset
        if isinstance(self.arguments_basis, Unset):
            arguments_basis = UNSET
        else:
            arguments_basis = self.arguments_basis

        timeout_decision: None | str | Unset
        if isinstance(self.timeout_decision, Unset):
            timeout_decision = UNSET
        elif isinstance(self.timeout_decision, ApprovalTimeoutDecisionEnum):
            timeout_decision = self.timeout_decision.value
        else:
            timeout_decision = self.timeout_decision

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

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        vessel_name: None | str | Unset
        if isinstance(self.vessel_name, Unset):
            vessel_name = UNSET
        else:
            vessel_name = self.vessel_name

        asked_by: None | str | Unset
        if isinstance(self.asked_by, Unset):
            asked_by = UNSET
        else:
            asked_by = self.asked_by

        recommendation: None | str | Unset
        if isinstance(self.recommendation, Unset):
            recommendation = UNSET
        else:
            recommendation = self.recommendation

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        group_key: None | str | Unset
        if isinstance(self.group_key, Unset):
            group_key = UNSET
        else:
            group_key = self.group_key

        escalation: dict[str, Any] | None | Unset
        if isinstance(self.escalation, Unset):
            escalation = UNSET
        elif isinstance(self.escalation, Escalation):
            escalation = self.escalation.to_dict()
        else:
            escalation = self.escalation

        dispute: dict[str, Any] | None | Unset
        if isinstance(self.dispute, Unset):
            dispute = UNSET
        elif isinstance(self.dispute, Dispute):
            dispute = self.dispute.to_dict()
        else:
            dispute = self.dispute

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Id": id,
                "Tier": tier,
                "Options": options,
                "Severity": severity,
                "Title": title,
                "Detail": detail,
                "Href": href,
                "Waits": waits,
                "WaitsKey": waits_key,
                "GroupAnswer": group_answer,
            }
        )
        if registry_key is not UNSET:
            field_dict["RegistryKey"] = registry_key
        if title_key is not UNSET:
            field_dict["TitleKey"] = title_key
        if message_key is not UNSET:
            field_dict["MessageKey"] = message_key
        if message_params is not UNSET:
            field_dict["MessageParams"] = message_params
        if entity_type is not UNSET:
            field_dict["EntityType"] = entity_type
        if entity_name is not UNSET:
            field_dict["EntityName"] = entity_name
        if environment_name is not UNSET:
            field_dict["EnvironmentName"] = environment_name
        if deployment_title is not UNSET:
            field_dict["DeploymentTitle"] = deployment_title
        if entity_id is not UNSET:
            field_dict["EntityId"] = entity_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if cli_permission is not UNSET:
            field_dict["CliPermission"] = cli_permission
        if question_set is not UNSET:
            field_dict["QuestionSet"] = question_set
        if missing_kind is not UNSET:
            field_dict["MissingKind"] = missing_kind
        if model_alert is not UNSET:
            field_dict["ModelAlert"] = model_alert
        if waiting_since_utc is not UNSET:
            field_dict["WaitingSinceUtc"] = waiting_since_utc
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if arguments_basis is not UNSET:
            field_dict["ArgumentsBasis"] = arguments_basis
        if timeout_decision is not UNSET:
            field_dict["TimeoutDecision"] = timeout_decision
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if vessel_name is not UNSET:
            field_dict["VesselName"] = vessel_name
        if asked_by is not UNSET:
            field_dict["AskedBy"] = asked_by
        if recommendation is not UNSET:
            field_dict["Recommendation"] = recommendation
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if group_key is not UNSET:
            field_dict["GroupKey"] = group_key
        if escalation is not UNSET:
            field_dict["Escalation"] = escalation
        if dispute is not UNSET:
            field_dict["Dispute"] = dispute

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.cli_permission_request import CliPermissionRequest  # noqa: PLC0415
        from ..models.conversation_question_set import ConversationQuestionSet  # noqa: PLC0415
        from ..models.dispute import Dispute  # noqa: PLC0415
        from ..models.escalation import Escalation  # noqa: PLC0415
        from ..models.inbox_item_message_params_type_0 import InboxItemMessageParamsType0  # noqa: PLC0415
        from ..models.model_alert import ModelAlert  # noqa: PLC0415
        from ..models.registry_key_status import RegistryKeyStatus  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = d.pop("Kind")

        id = d.pop("Id")

        tier = InboxTierEnum(d.pop("Tier"))

        options = cast(list[str], d.pop("Options"))

        severity = InboxSeverityEnum(d.pop("Severity"))

        title = d.pop("Title")

        detail = d.pop("Detail")

        href = d.pop("Href")

        waits = d.pop("Waits")

        waits_key = d.pop("WaitsKey")

        group_answer = d.pop("GroupAnswer")

        def _parse_registry_key(data: object) -> None | RegistryKeyStatus | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                registry_key_type_0 = RegistryKeyStatus.from_dict(data)

                return registry_key_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RegistryKeyStatus | Unset, data)

        registry_key = _parse_registry_key(d.pop("RegistryKey", UNSET))

        def _parse_title_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title_key = _parse_title_key(d.pop("TitleKey", UNSET))

        def _parse_message_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_key = _parse_message_key(d.pop("MessageKey", UNSET))

        def _parse_message_params(data: object) -> InboxItemMessageParamsType0 | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                message_params_type_0 = InboxItemMessageParamsType0.from_dict(data)

                return message_params_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(InboxItemMessageParamsType0 | None | Unset, data)

        message_params = _parse_message_params(d.pop("MessageParams", UNSET))

        def _parse_entity_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entity_type = _parse_entity_type(d.pop("EntityType", UNSET))

        def _parse_entity_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entity_name = _parse_entity_name(d.pop("EntityName", UNSET))

        def _parse_environment_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        environment_name = _parse_environment_name(d.pop("EnvironmentName", UNSET))

        def _parse_deployment_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deployment_title = _parse_deployment_title(d.pop("DeploymentTitle", UNSET))

        def _parse_entity_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        entity_id = _parse_entity_id(d.pop("EntityId", UNSET))

        def _parse_executive_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive_id = _parse_executive_id(d.pop("ExecutiveId", UNSET))

        def _parse_cli_permission(data: object) -> CliPermissionRequest | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                cli_permission_type_0 = CliPermissionRequest.from_dict(data)

                return cli_permission_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CliPermissionRequest | None | Unset, data)

        cli_permission = _parse_cli_permission(d.pop("CliPermission", UNSET))

        def _parse_question_set(data: object) -> ConversationQuestionSet | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                question_set_type_0 = ConversationQuestionSet.from_dict(data)

                return question_set_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ConversationQuestionSet | None | Unset, data)

        question_set = _parse_question_set(d.pop("QuestionSet", UNSET))

        def _parse_missing_kind(data: object) -> AuthorityKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                missing_kind_type_0 = AuthorityKindEnum(data)

                return missing_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AuthorityKindEnum | None | Unset, data)

        missing_kind = _parse_missing_kind(d.pop("MissingKind", UNSET))

        def _parse_model_alert(data: object) -> ModelAlert | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                model_alert_type_0 = ModelAlert.from_dict(data)

                return model_alert_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ModelAlert | None | Unset, data)

        model_alert = _parse_model_alert(d.pop("ModelAlert", UNSET))

        def _parse_waiting_since_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                waiting_since_utc_type_0 = datetime.datetime.fromisoformat(data)

                return waiting_since_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        waiting_since_utc = _parse_waiting_since_utc(d.pop("WaitingSinceUtc", UNSET))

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

        def _parse_arguments_basis(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        arguments_basis = _parse_arguments_basis(d.pop("ArgumentsBasis", UNSET))

        def _parse_timeout_decision(data: object) -> ApprovalTimeoutDecisionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                timeout_decision_type_0 = ApprovalTimeoutDecisionEnum(data)

                return timeout_decision_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ApprovalTimeoutDecisionEnum | None | Unset, data)

        timeout_decision = _parse_timeout_decision(d.pop("TimeoutDecision", UNSET))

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

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_vessel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_name = _parse_vessel_name(d.pop("VesselName", UNSET))

        def _parse_asked_by(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        asked_by = _parse_asked_by(d.pop("AskedBy", UNSET))

        def _parse_recommendation(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        recommendation = _parse_recommendation(d.pop("Recommendation", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_group_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        group_key = _parse_group_key(d.pop("GroupKey", UNSET))

        def _parse_escalation(data: object) -> Escalation | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                escalation_type_0 = Escalation.from_dict(data)

                return escalation_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(Escalation | None | Unset, data)

        escalation = _parse_escalation(d.pop("Escalation", UNSET))

        def _parse_dispute(data: object) -> Dispute | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                dispute_type_0 = Dispute.from_dict(data)

                return dispute_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(Dispute | None | Unset, data)

        dispute = _parse_dispute(d.pop("Dispute", UNSET))

        inbox_item = cls(
            kind=kind,
            id=id,
            tier=tier,
            options=options,
            severity=severity,
            title=title,
            detail=detail,
            href=href,
            waits=waits,
            waits_key=waits_key,
            group_answer=group_answer,
            registry_key=registry_key,
            title_key=title_key,
            message_key=message_key,
            message_params=message_params,
            entity_type=entity_type,
            entity_name=entity_name,
            environment_name=environment_name,
            deployment_title=deployment_title,
            entity_id=entity_id,
            executive_id=executive_id,
            cli_permission=cli_permission,
            question_set=question_set,
            missing_kind=missing_kind,
            model_alert=model_alert,
            waiting_since_utc=waiting_since_utc,
            expires_utc=expires_utc,
            arguments_basis=arguments_basis,
            timeout_decision=timeout_decision,
            employee_id=employee_id,
            employee_name=employee_name,
            vessel_id=vessel_id,
            vessel_name=vessel_name,
            asked_by=asked_by,
            recommendation=recommendation,
            lineage_id=lineage_id,
            group_key=group_key,
            escalation=escalation,
            dispute=dispute,
        )

        inbox_item.additional_properties = d
        return inbox_item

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
