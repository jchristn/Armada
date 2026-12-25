from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_kind_enum import AuthorityKindEnum
from ..models.authority_reason_enum import AuthorityReasonEnum
from ..models.credential_client_enum import CredentialClientEnum
from ..models.proposal_basis_enum import ProposalBasisEnum
from ..models.proposal_source_enum import ProposalSourceEnum
from ..models.proposal_status_enum import ProposalStatusEnum
from ..models.proposal_wait_enum import ProposalWaitEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.authority_approver import AuthorityApprover
    from ..models.authority_place import AuthorityPlace
    from ..models.standing_allow_preview import StandingAllowPreview


T = TypeVar("T", bound="Proposal")

_WIRE_NAMES = camel_names(
    "Id",
    "ConversationId",
    "ToolName",
    "ArgumentsText",
    "SummaryText",
    "Source",
    "Status",
    "CreatedUtc",
    "LastUpdateUtc",
    "ArgumentsBasis",
    "FilesChanged",
    "LinesAdded",
    "LinesRemoved",
    "TenantId",
    "UserId",
    "EmployeeId",
    "TurnId",
    "LineageId",
    "MessageId",
    "ResultText",
    "ErrorText",
    "DecidedByUserId",
    "DecidedByEmployeeId",
    "DecidedUtc",
    "ExecutedUtc",
    "ExpiresUtc",
    "ExecutiveId",
    "MissionId",
    "Reason",
    "MissingKind",
    "ReasonText",
    "BasisKind",
    "BasisReference",
    "BasisValue",
    "WaitReason",
    "DecidedClient",
    "DecidedCredentialId",
    "DecisionReason",
    "GrantedItemId",
    "StandingApprovalId",
    "DiffText",
    "Approvers",
    "StandingAllow",
    "MissingPlace",
)


@_attrs_define
class Proposal:
    """
    Attributes:
        id (str):
        conversation_id (str):
        tool_name (str):
        arguments_text (str):
        summary_text (str):
        source (ProposalSourceEnum):
        status (ProposalStatusEnum):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        arguments_basis (str):
        files_changed (int):
        lines_added (int):
        lines_removed (int):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        employee_id (None | str | Unset):
        turn_id (None | str | Unset):
        lineage_id (None | str | Unset):
        message_id (None | str | Unset):
        result_text (None | str | Unset):
        error_text (None | str | Unset):
        decided_by_user_id (None | str | Unset):
        decided_by_employee_id (None | str | Unset):
        decided_utc (datetime.datetime | None | Unset):
        executed_utc (datetime.datetime | None | Unset):
        expires_utc (datetime.datetime | None | Unset):
        executive_id (None | str | Unset):
        mission_id (None | str | Unset):
        reason (AuthorityReasonEnum | None | Unset):
        missing_kind (AuthorityKindEnum | None | Unset):
        reason_text (None | str | Unset):
        basis_kind (None | ProposalBasisEnum | Unset):
        basis_reference (None | str | Unset):
        basis_value (None | str | Unset):
        wait_reason (None | ProposalWaitEnum | Unset):
        decided_client (CredentialClientEnum | None | Unset):
        decided_credential_id (None | str | Unset):
        decision_reason (None | str | Unset):
        granted_item_id (None | str | Unset):
        standing_approval_id (None | str | Unset):
        diff_text (None | str | Unset):
        approvers (list[AuthorityApprover] | None | Unset):
        standing_allow (None | StandingAllowPreview | Unset):
        missing_place (list[AuthorityPlace] | None | Unset):
    """

    id: str
    conversation_id: str
    tool_name: str
    arguments_text: str
    summary_text: str
    source: ProposalSourceEnum
    status: ProposalStatusEnum
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    arguments_basis: str
    files_changed: int
    lines_added: int
    lines_removed: int
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    turn_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    message_id: None | str | Unset = UNSET
    result_text: None | str | Unset = UNSET
    error_text: None | str | Unset = UNSET
    decided_by_user_id: None | str | Unset = UNSET
    decided_by_employee_id: None | str | Unset = UNSET
    decided_utc: datetime.datetime | None | Unset = UNSET
    executed_utc: datetime.datetime | None | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    mission_id: None | str | Unset = UNSET
    reason: AuthorityReasonEnum | None | Unset = UNSET
    missing_kind: AuthorityKindEnum | None | Unset = UNSET
    reason_text: None | str | Unset = UNSET
    basis_kind: None | ProposalBasisEnum | Unset = UNSET
    basis_reference: None | str | Unset = UNSET
    basis_value: None | str | Unset = UNSET
    wait_reason: None | ProposalWaitEnum | Unset = UNSET
    decided_client: CredentialClientEnum | None | Unset = UNSET
    decided_credential_id: None | str | Unset = UNSET
    decision_reason: None | str | Unset = UNSET
    granted_item_id: None | str | Unset = UNSET
    standing_approval_id: None | str | Unset = UNSET
    diff_text: None | str | Unset = UNSET
    approvers: list[AuthorityApprover] | None | Unset = UNSET
    standing_allow: None | StandingAllowPreview | Unset = UNSET
    missing_place: list[AuthorityPlace] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.standing_allow_preview import StandingAllowPreview  # noqa: PLC0415

        id = self.id

        conversation_id = self.conversation_id

        tool_name = self.tool_name

        arguments_text = self.arguments_text

        summary_text = self.summary_text

        source = self.source.value

        status = self.status.value

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        arguments_basis = self.arguments_basis

        files_changed = self.files_changed

        lines_added = self.lines_added

        lines_removed = self.lines_removed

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

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        turn_id: None | str | Unset
        if isinstance(self.turn_id, Unset):
            turn_id = UNSET
        else:
            turn_id = self.turn_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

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

        decided_by_employee_id: None | str | Unset
        if isinstance(self.decided_by_employee_id, Unset):
            decided_by_employee_id = UNSET
        else:
            decided_by_employee_id = self.decided_by_employee_id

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

        executive_id: None | str | Unset
        if isinstance(self.executive_id, Unset):
            executive_id = UNSET
        else:
            executive_id = self.executive_id

        mission_id: None | str | Unset
        if isinstance(self.mission_id, Unset):
            mission_id = UNSET
        else:
            mission_id = self.mission_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        elif isinstance(self.reason, AuthorityReasonEnum):
            reason = self.reason.value
        else:
            reason = self.reason

        missing_kind: None | str | Unset
        if isinstance(self.missing_kind, Unset):
            missing_kind = UNSET
        elif isinstance(self.missing_kind, AuthorityKindEnum):
            missing_kind = self.missing_kind.value
        else:
            missing_kind = self.missing_kind

        reason_text: None | str | Unset
        if isinstance(self.reason_text, Unset):
            reason_text = UNSET
        else:
            reason_text = self.reason_text

        basis_kind: None | str | Unset
        if isinstance(self.basis_kind, Unset):
            basis_kind = UNSET
        elif isinstance(self.basis_kind, ProposalBasisEnum):
            basis_kind = self.basis_kind.value
        else:
            basis_kind = self.basis_kind

        basis_reference: None | str | Unset
        if isinstance(self.basis_reference, Unset):
            basis_reference = UNSET
        else:
            basis_reference = self.basis_reference

        basis_value: None | str | Unset
        if isinstance(self.basis_value, Unset):
            basis_value = UNSET
        else:
            basis_value = self.basis_value

        wait_reason: None | str | Unset
        if isinstance(self.wait_reason, Unset):
            wait_reason = UNSET
        elif isinstance(self.wait_reason, ProposalWaitEnum):
            wait_reason = self.wait_reason.value
        else:
            wait_reason = self.wait_reason

        decided_client: None | str | Unset
        if isinstance(self.decided_client, Unset):
            decided_client = UNSET
        elif isinstance(self.decided_client, CredentialClientEnum):
            decided_client = self.decided_client.value
        else:
            decided_client = self.decided_client

        decided_credential_id: None | str | Unset
        if isinstance(self.decided_credential_id, Unset):
            decided_credential_id = UNSET
        else:
            decided_credential_id = self.decided_credential_id

        decision_reason: None | str | Unset
        if isinstance(self.decision_reason, Unset):
            decision_reason = UNSET
        else:
            decision_reason = self.decision_reason

        granted_item_id: None | str | Unset
        if isinstance(self.granted_item_id, Unset):
            granted_item_id = UNSET
        else:
            granted_item_id = self.granted_item_id

        standing_approval_id: None | str | Unset
        if isinstance(self.standing_approval_id, Unset):
            standing_approval_id = UNSET
        else:
            standing_approval_id = self.standing_approval_id

        diff_text: None | str | Unset
        if isinstance(self.diff_text, Unset):
            diff_text = UNSET
        else:
            diff_text = self.diff_text

        approvers: list[dict[str, Any]] | None | Unset
        if isinstance(self.approvers, Unset):
            approvers = UNSET
        elif isinstance(self.approvers, list):
            approvers = []
            for approvers_type_0_item_data in self.approvers:
                approvers_type_0_item = approvers_type_0_item_data.to_dict()
                approvers.append(approvers_type_0_item)

        else:
            approvers = self.approvers

        standing_allow: dict[str, Any] | None | Unset
        if isinstance(self.standing_allow, Unset):
            standing_allow = UNSET
        elif isinstance(self.standing_allow, StandingAllowPreview):
            standing_allow = self.standing_allow.to_dict()
        else:
            standing_allow = self.standing_allow

        missing_place: list[dict[str, Any]] | None | Unset
        if isinstance(self.missing_place, Unset):
            missing_place = UNSET
        elif isinstance(self.missing_place, list):
            missing_place = []
            for missing_place_type_0_item_data in self.missing_place:
                missing_place_type_0_item = missing_place_type_0_item_data.to_dict()
                missing_place.append(missing_place_type_0_item)

        else:
            missing_place = self.missing_place

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "ConversationId": conversation_id,
                "ToolName": tool_name,
                "ArgumentsText": arguments_text,
                "SummaryText": summary_text,
                "Source": source,
                "Status": status,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
                "ArgumentsBasis": arguments_basis,
                "FilesChanged": files_changed,
                "LinesAdded": lines_added,
                "LinesRemoved": lines_removed,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if message_id is not UNSET:
            field_dict["MessageId"] = message_id
        if result_text is not UNSET:
            field_dict["ResultText"] = result_text
        if error_text is not UNSET:
            field_dict["ErrorText"] = error_text
        if decided_by_user_id is not UNSET:
            field_dict["DecidedByUserId"] = decided_by_user_id
        if decided_by_employee_id is not UNSET:
            field_dict["DecidedByEmployeeId"] = decided_by_employee_id
        if decided_utc is not UNSET:
            field_dict["DecidedUtc"] = decided_utc
        if executed_utc is not UNSET:
            field_dict["ExecutedUtc"] = executed_utc
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if mission_id is not UNSET:
            field_dict["MissionId"] = mission_id
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if missing_kind is not UNSET:
            field_dict["MissingKind"] = missing_kind
        if reason_text is not UNSET:
            field_dict["ReasonText"] = reason_text
        if basis_kind is not UNSET:
            field_dict["BasisKind"] = basis_kind
        if basis_reference is not UNSET:
            field_dict["BasisReference"] = basis_reference
        if basis_value is not UNSET:
            field_dict["BasisValue"] = basis_value
        if wait_reason is not UNSET:
            field_dict["WaitReason"] = wait_reason
        if decided_client is not UNSET:
            field_dict["DecidedClient"] = decided_client
        if decided_credential_id is not UNSET:
            field_dict["DecidedCredentialId"] = decided_credential_id
        if decision_reason is not UNSET:
            field_dict["DecisionReason"] = decision_reason
        if granted_item_id is not UNSET:
            field_dict["GrantedItemId"] = granted_item_id
        if standing_approval_id is not UNSET:
            field_dict["StandingApprovalId"] = standing_approval_id
        if diff_text is not UNSET:
            field_dict["DiffText"] = diff_text
        if approvers is not UNSET:
            field_dict["Approvers"] = approvers
        if standing_allow is not UNSET:
            field_dict["StandingAllow"] = standing_allow
        if missing_place is not UNSET:
            field_dict["MissingPlace"] = missing_place

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_approver import AuthorityApprover  # noqa: PLC0415
        from ..models.authority_place import AuthorityPlace  # noqa: PLC0415
        from ..models.standing_allow_preview import StandingAllowPreview  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        conversation_id = d.pop("ConversationId")

        tool_name = d.pop("ToolName")

        arguments_text = d.pop("ArgumentsText")

        summary_text = d.pop("SummaryText")

        source = ProposalSourceEnum(d.pop("Source"))

        status = ProposalStatusEnum(d.pop("Status"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        arguments_basis = d.pop("ArgumentsBasis")

        files_changed = d.pop("FilesChanged")

        lines_added = d.pop("LinesAdded")

        lines_removed = d.pop("LinesRemoved")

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

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        turn_id = _parse_turn_id(d.pop("TurnId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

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

        def _parse_decided_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        decided_by_employee_id = _parse_decided_by_employee_id(d.pop("DecidedByEmployeeId", UNSET))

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

        def _parse_executive_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive_id = _parse_executive_id(d.pop("ExecutiveId", UNSET))

        def _parse_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_id = _parse_mission_id(d.pop("MissionId", UNSET))

        def _parse_reason(data: object) -> AuthorityReasonEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                reason_type_0 = AuthorityReasonEnum(data)

                return reason_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AuthorityReasonEnum | None | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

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

        def _parse_reason_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason_text = _parse_reason_text(d.pop("ReasonText", UNSET))

        def _parse_basis_kind(data: object) -> None | ProposalBasisEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                basis_kind_type_0 = ProposalBasisEnum(data)

                return basis_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ProposalBasisEnum | Unset, data)

        basis_kind = _parse_basis_kind(d.pop("BasisKind", UNSET))

        def _parse_basis_reference(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        basis_reference = _parse_basis_reference(d.pop("BasisReference", UNSET))

        def _parse_basis_value(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        basis_value = _parse_basis_value(d.pop("BasisValue", UNSET))

        def _parse_wait_reason(data: object) -> None | ProposalWaitEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                wait_reason_type_0 = ProposalWaitEnum(data)

                return wait_reason_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ProposalWaitEnum | Unset, data)

        wait_reason = _parse_wait_reason(d.pop("WaitReason", UNSET))

        def _parse_decided_client(data: object) -> CredentialClientEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                decided_client_type_0 = CredentialClientEnum(data)

                return decided_client_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CredentialClientEnum | None | Unset, data)

        decided_client = _parse_decided_client(d.pop("DecidedClient", UNSET))

        def _parse_decided_credential_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        decided_credential_id = _parse_decided_credential_id(d.pop("DecidedCredentialId", UNSET))

        def _parse_decision_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        decision_reason = _parse_decision_reason(d.pop("DecisionReason", UNSET))

        def _parse_granted_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        granted_item_id = _parse_granted_item_id(d.pop("GrantedItemId", UNSET))

        def _parse_standing_approval_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        standing_approval_id = _parse_standing_approval_id(d.pop("StandingApprovalId", UNSET))

        def _parse_diff_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        diff_text = _parse_diff_text(d.pop("DiffText", UNSET))

        def _parse_approvers(data: object) -> list[AuthorityApprover] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                approvers_type_0 = []
                _approvers_type_0 = data
                for approvers_type_0_item_data in _approvers_type_0:
                    approvers_type_0_item = AuthorityApprover.from_dict(approvers_type_0_item_data)

                    approvers_type_0.append(approvers_type_0_item)

                return approvers_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[AuthorityApprover] | None | Unset, data)

        approvers = _parse_approvers(d.pop("Approvers", UNSET))

        def _parse_standing_allow(data: object) -> None | StandingAllowPreview | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                standing_allow_type_0 = StandingAllowPreview.from_dict(data)

                return standing_allow_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StandingAllowPreview | Unset, data)

        standing_allow = _parse_standing_allow(d.pop("StandingAllow", UNSET))

        def _parse_missing_place(data: object) -> list[AuthorityPlace] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                missing_place_type_0 = []
                _missing_place_type_0 = data
                for missing_place_type_0_item_data in _missing_place_type_0:
                    missing_place_type_0_item = AuthorityPlace.from_dict(missing_place_type_0_item_data)

                    missing_place_type_0.append(missing_place_type_0_item)

                return missing_place_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[AuthorityPlace] | None | Unset, data)

        missing_place = _parse_missing_place(d.pop("MissingPlace", UNSET))

        proposal = cls(
            id=id,
            conversation_id=conversation_id,
            tool_name=tool_name,
            arguments_text=arguments_text,
            summary_text=summary_text,
            source=source,
            status=status,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            arguments_basis=arguments_basis,
            files_changed=files_changed,
            lines_added=lines_added,
            lines_removed=lines_removed,
            tenant_id=tenant_id,
            user_id=user_id,
            employee_id=employee_id,
            turn_id=turn_id,
            lineage_id=lineage_id,
            message_id=message_id,
            result_text=result_text,
            error_text=error_text,
            decided_by_user_id=decided_by_user_id,
            decided_by_employee_id=decided_by_employee_id,
            decided_utc=decided_utc,
            executed_utc=executed_utc,
            expires_utc=expires_utc,
            executive_id=executive_id,
            mission_id=mission_id,
            reason=reason,
            missing_kind=missing_kind,
            reason_text=reason_text,
            basis_kind=basis_kind,
            basis_reference=basis_reference,
            basis_value=basis_value,
            wait_reason=wait_reason,
            decided_client=decided_client,
            decided_credential_id=decided_credential_id,
            decision_reason=decision_reason,
            granted_item_id=granted_item_id,
            standing_approval_id=standing_approval_id,
            diff_text=diff_text,
            approvers=approvers,
            standing_allow=standing_allow,
            missing_place=missing_place,
        )

        proposal.additional_properties = d
        return proposal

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
