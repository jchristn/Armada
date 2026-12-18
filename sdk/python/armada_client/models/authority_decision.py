from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_kind_enum import AuthorityKindEnum
from ..models.authority_outcome_enum import AuthorityOutcomeEnum
from ..models.authority_reason_enum import AuthorityReasonEnum
from ..models.lendable_approval_enum import LendableApprovalEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_approver import AuthorityApprover
    from ..models.authority_scope import AuthorityScope


T = TypeVar("T", bound="AuthorityDecision")

_WIRE_NAMES = camel_names(
    "Outcome",
    "Reason",
    "Act",
    "Message",
    "ItemIds",
    "MissingScopes",
    "Approvers",
    "Code",
    "MissingKind",
    "LentKind",
)


@_attrs_define
class AuthorityDecision:
    """
    Attributes:
        outcome (AuthorityOutcomeEnum):
        reason (AuthorityReasonEnum):
        act (str):
        message (str):
        item_ids (list[str]):
        missing_scopes (list[AuthorityScope]):
        approvers (list[AuthorityApprover]):
        code (None | str | Unset):
        missing_kind (AuthorityKindEnum | None | Unset):
        lent_kind (LendableApprovalEnum | None | Unset):
    """

    outcome: AuthorityOutcomeEnum
    reason: AuthorityReasonEnum
    act: str
    message: str
    item_ids: list[str]
    missing_scopes: list[AuthorityScope]
    approvers: list[AuthorityApprover]
    code: None | str | Unset = UNSET
    missing_kind: AuthorityKindEnum | None | Unset = UNSET
    lent_kind: LendableApprovalEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        outcome = self.outcome.value

        reason = self.reason.value

        act = self.act

        message = self.message

        item_ids = self.item_ids

        missing_scopes = []
        for missing_scopes_item_data in self.missing_scopes:
            missing_scopes_item = missing_scopes_item_data.to_dict()
            missing_scopes.append(missing_scopes_item)

        approvers = []
        for approvers_item_data in self.approvers:
            approvers_item = approvers_item_data.to_dict()
            approvers.append(approvers_item)

        code: None | str | Unset
        if isinstance(self.code, Unset):
            code = UNSET
        else:
            code = self.code

        missing_kind: None | str | Unset
        if isinstance(self.missing_kind, Unset):
            missing_kind = UNSET
        elif isinstance(self.missing_kind, AuthorityKindEnum):
            missing_kind = self.missing_kind.value
        else:
            missing_kind = self.missing_kind

        lent_kind: None | str | Unset
        if isinstance(self.lent_kind, Unset):
            lent_kind = UNSET
        elif isinstance(self.lent_kind, LendableApprovalEnum):
            lent_kind = self.lent_kind.value
        else:
            lent_kind = self.lent_kind

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Outcome": outcome,
                "Reason": reason,
                "Act": act,
                "Message": message,
                "ItemIds": item_ids,
                "MissingScopes": missing_scopes,
                "Approvers": approvers,
            }
        )
        if code is not UNSET:
            field_dict["Code"] = code
        if missing_kind is not UNSET:
            field_dict["MissingKind"] = missing_kind
        if lent_kind is not UNSET:
            field_dict["LentKind"] = lent_kind

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_approver import AuthorityApprover  # noqa: PLC0415
        from ..models.authority_scope import AuthorityScope  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        outcome = AuthorityOutcomeEnum(d.pop("Outcome"))

        reason = AuthorityReasonEnum(d.pop("Reason"))

        act = d.pop("Act")

        message = d.pop("Message")

        item_ids = cast(list[str], d.pop("ItemIds"))

        missing_scopes = []
        _missing_scopes = d.pop("MissingScopes")
        for missing_scopes_item_data in _missing_scopes:
            missing_scopes_item = AuthorityScope.from_dict(missing_scopes_item_data)

            missing_scopes.append(missing_scopes_item)

        approvers = []
        _approvers = d.pop("Approvers")
        for approvers_item_data in _approvers:
            approvers_item = AuthorityApprover.from_dict(approvers_item_data)

            approvers.append(approvers_item)

        def _parse_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        code = _parse_code(d.pop("Code", UNSET))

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

        def _parse_lent_kind(data: object) -> LendableApprovalEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                lent_kind_type_0 = LendableApprovalEnum(data)

                return lent_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(LendableApprovalEnum | None | Unset, data)

        lent_kind = _parse_lent_kind(d.pop("LentKind", UNSET))

        authority_decision = cls(
            outcome=outcome,
            reason=reason,
            act=act,
            message=message,
            item_ids=item_ids,
            missing_scopes=missing_scopes,
            approvers=approvers,
            code=code,
            missing_kind=missing_kind,
            lent_kind=lent_kind,
        )

        authority_decision.additional_properties = d
        return authority_decision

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
