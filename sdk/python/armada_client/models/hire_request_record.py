from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_kind_enum import AuthorityKindEnum
from ..models.proposal_status_enum import ProposalStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.hire_request import HireRequest


T = TypeVar("T", bound="HireRequestRecord")

_WIRE_NAMES = camel_names(
    "Id",
    "Status",
    "Hire",
    "Summary",
    "CreatedUtc",
    "TenantId",
    "EmployeeId",
    "EmployeeName",
    "ConversationId",
    "LineageId",
    "ArgumentsBasis",
    "ReasonText",
    "MissingKind",
    "DecidedByUserId",
    "DecidedUtc",
    "DecisionReason",
    "ResultText",
)


@_attrs_define
class HireRequestRecord:
    """
    Attributes:
        id (str):
        status (ProposalStatusEnum):
        hire (HireRequest):
        summary (str):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
        conversation_id (None | str | Unset):
        lineage_id (None | str | Unset):
        arguments_basis (None | str | Unset):
        reason_text (None | str | Unset):
        missing_kind (AuthorityKindEnum | None | Unset):
        decided_by_user_id (None | str | Unset):
        decided_utc (datetime.datetime | None | Unset):
        decision_reason (None | str | Unset):
        result_text (None | str | Unset):
    """

    id: str
    status: ProposalStatusEnum
    hire: HireRequest
    summary: str
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    conversation_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    arguments_basis: None | str | Unset = UNSET
    reason_text: None | str | Unset = UNSET
    missing_kind: AuthorityKindEnum | None | Unset = UNSET
    decided_by_user_id: None | str | Unset = UNSET
    decided_utc: datetime.datetime | None | Unset = UNSET
    decision_reason: None | str | Unset = UNSET
    result_text: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        status = self.status.value

        hire = self.hire.to_dict()

        summary = self.summary

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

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

        arguments_basis: None | str | Unset
        if isinstance(self.arguments_basis, Unset):
            arguments_basis = UNSET
        else:
            arguments_basis = self.arguments_basis

        reason_text: None | str | Unset
        if isinstance(self.reason_text, Unset):
            reason_text = UNSET
        else:
            reason_text = self.reason_text

        missing_kind: None | str | Unset
        if isinstance(self.missing_kind, Unset):
            missing_kind = UNSET
        elif isinstance(self.missing_kind, AuthorityKindEnum):
            missing_kind = self.missing_kind.value
        else:
            missing_kind = self.missing_kind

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

        decision_reason: None | str | Unset
        if isinstance(self.decision_reason, Unset):
            decision_reason = UNSET
        else:
            decision_reason = self.decision_reason

        result_text: None | str | Unset
        if isinstance(self.result_text, Unset):
            result_text = UNSET
        else:
            result_text = self.result_text

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Status": status,
                "Hire": hire,
                "Summary": summary,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if conversation_id is not UNSET:
            field_dict["ConversationId"] = conversation_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if arguments_basis is not UNSET:
            field_dict["ArgumentsBasis"] = arguments_basis
        if reason_text is not UNSET:
            field_dict["ReasonText"] = reason_text
        if missing_kind is not UNSET:
            field_dict["MissingKind"] = missing_kind
        if decided_by_user_id is not UNSET:
            field_dict["DecidedByUserId"] = decided_by_user_id
        if decided_utc is not UNSET:
            field_dict["DecidedUtc"] = decided_utc
        if decision_reason is not UNSET:
            field_dict["DecisionReason"] = decision_reason
        if result_text is not UNSET:
            field_dict["ResultText"] = result_text

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.hire_request import HireRequest  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        status = ProposalStatusEnum(d.pop("Status"))

        hire = HireRequest.from_dict(d.pop("Hire"))

        summary = d.pop("Summary")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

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

        def _parse_arguments_basis(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        arguments_basis = _parse_arguments_basis(d.pop("ArgumentsBasis", UNSET))

        def _parse_reason_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason_text = _parse_reason_text(d.pop("ReasonText", UNSET))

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

        def _parse_decision_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        decision_reason = _parse_decision_reason(d.pop("DecisionReason", UNSET))

        def _parse_result_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        result_text = _parse_result_text(d.pop("ResultText", UNSET))

        hire_request_record = cls(
            id=id,
            status=status,
            hire=hire,
            summary=summary,
            created_utc=created_utc,
            tenant_id=tenant_id,
            employee_id=employee_id,
            employee_name=employee_name,
            conversation_id=conversation_id,
            lineage_id=lineage_id,
            arguments_basis=arguments_basis,
            reason_text=reason_text,
            missing_kind=missing_kind,
            decided_by_user_id=decided_by_user_id,
            decided_utc=decided_utc,
            decision_reason=decision_reason,
            result_text=result_text,
        )

        hire_request_record.additional_properties = d
        return hire_request_record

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
