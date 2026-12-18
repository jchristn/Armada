from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.lent_approval_input import LentApprovalInput


T = TypeVar("T", bound="LentApprovalsInput")

_WIRE_NAMES = camel_names(
    "CredentialId",
    "Approvals",
)


@_attrs_define
class LentApprovalsInput:
    """
    Attributes:
        credential_id (str | Unset):
        approvals (list[LentApprovalInput] | Unset):
    """

    credential_id: str | Unset = UNSET
    approvals: list[LentApprovalInput] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        credential_id = self.credential_id

        approvals: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.approvals, Unset):
            approvals = []
            for approvals_item_data in self.approvals:
                approvals_item = approvals_item_data.to_dict()
                approvals.append(approvals_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if credential_id is not UNSET:
            field_dict["CredentialId"] = credential_id
        if approvals is not UNSET:
            field_dict["Approvals"] = approvals

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.lent_approval_input import LentApprovalInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        credential_id = d.pop("CredentialId", UNSET)

        _approvals = d.pop("Approvals", UNSET)
        approvals: list[LentApprovalInput] | Unset = UNSET
        if _approvals is not UNSET:
            approvals = []
            for approvals_item_data in _approvals:
                approvals_item = LentApprovalInput.from_dict(approvals_item_data)

                approvals.append(approvals_item)

        lent_approvals_input = cls(
            credential_id=credential_id,
            approvals=approvals,
        )

        lent_approvals_input.additional_properties = d
        return lent_approvals_input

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
