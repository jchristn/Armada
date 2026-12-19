from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_item_state_enum import AuthorityItemStateEnum
from ..models.authority_kind_enum import AuthorityKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.authority_scope import AuthorityScope


T = TypeVar("T", bound="AuthorityItem")

_WIRE_NAMES = camel_names(
    "Id",
    "EmployeeId",
    "Kind",
    "Scopes",
    "Delegable",
    "TrialRequired",
    "AfterUntrusted",
    "State",
    "CreatedUtc",
    "TenantId",
    "ParallelLimit",
    "HeadcountLimit",
    "DepthLimit",
    "RetuneLimit",
    "RetunePeriodHours",
    "RatePerHour",
    "GrantedByUserId",
    "GrantedByEmployeeId",
    "SourceItemId",
    "Reason",
    "ExpiresUtc",
    "RevokedUtc",
    "RevokedByUserId",
    "StoppedNoticeUtc",
    "FromProposalId",
    "LastUsedUtc",
)


@_attrs_define
class AuthorityItem:
    """
    Attributes:
        id (str):
        employee_id (str):
        kind (AuthorityKindEnum):
        scopes (list[AuthorityScope]):
        delegable (bool):
        trial_required (bool):
        after_untrusted (bool):
        state (AuthorityItemStateEnum):
        created_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        parallel_limit (int | None | Unset):
        headcount_limit (int | None | Unset):
        depth_limit (int | None | Unset):
        retune_limit (int | None | Unset):
        retune_period_hours (int | None | Unset):
        rate_per_hour (int | None | Unset):
        granted_by_user_id (None | str | Unset):
        granted_by_employee_id (None | str | Unset):
        source_item_id (None | str | Unset):
        reason (None | str | Unset):
        expires_utc (datetime.datetime | None | Unset):
        revoked_utc (datetime.datetime | None | Unset):
        revoked_by_user_id (None | str | Unset):
        stopped_notice_utc (datetime.datetime | None | Unset):
        from_proposal_id (None | str | Unset):
        last_used_utc (datetime.datetime | None | Unset):
    """

    id: str
    employee_id: str
    kind: AuthorityKindEnum
    scopes: list[AuthorityScope]
    delegable: bool
    trial_required: bool
    after_untrusted: bool
    state: AuthorityItemStateEnum
    created_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    parallel_limit: int | None | Unset = UNSET
    headcount_limit: int | None | Unset = UNSET
    depth_limit: int | None | Unset = UNSET
    retune_limit: int | None | Unset = UNSET
    retune_period_hours: int | None | Unset = UNSET
    rate_per_hour: int | None | Unset = UNSET
    granted_by_user_id: None | str | Unset = UNSET
    granted_by_employee_id: None | str | Unset = UNSET
    source_item_id: None | str | Unset = UNSET
    reason: None | str | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    revoked_utc: datetime.datetime | None | Unset = UNSET
    revoked_by_user_id: None | str | Unset = UNSET
    stopped_notice_utc: datetime.datetime | None | Unset = UNSET
    from_proposal_id: None | str | Unset = UNSET
    last_used_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        employee_id = self.employee_id

        kind = self.kind.value

        scopes = []
        for scopes_item_data in self.scopes:
            scopes_item = scopes_item_data.to_dict()
            scopes.append(scopes_item)

        delegable = self.delegable

        trial_required = self.trial_required

        after_untrusted = self.after_untrusted

        state = self.state.value

        created_utc = utc_text(self.created_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        parallel_limit: int | None | Unset
        if isinstance(self.parallel_limit, Unset):
            parallel_limit = UNSET
        else:
            parallel_limit = self.parallel_limit

        headcount_limit: int | None | Unset
        if isinstance(self.headcount_limit, Unset):
            headcount_limit = UNSET
        else:
            headcount_limit = self.headcount_limit

        depth_limit: int | None | Unset
        if isinstance(self.depth_limit, Unset):
            depth_limit = UNSET
        else:
            depth_limit = self.depth_limit

        retune_limit: int | None | Unset
        if isinstance(self.retune_limit, Unset):
            retune_limit = UNSET
        else:
            retune_limit = self.retune_limit

        retune_period_hours: int | None | Unset
        if isinstance(self.retune_period_hours, Unset):
            retune_period_hours = UNSET
        else:
            retune_period_hours = self.retune_period_hours

        rate_per_hour: int | None | Unset
        if isinstance(self.rate_per_hour, Unset):
            rate_per_hour = UNSET
        else:
            rate_per_hour = self.rate_per_hour

        granted_by_user_id: None | str | Unset
        if isinstance(self.granted_by_user_id, Unset):
            granted_by_user_id = UNSET
        else:
            granted_by_user_id = self.granted_by_user_id

        granted_by_employee_id: None | str | Unset
        if isinstance(self.granted_by_employee_id, Unset):
            granted_by_employee_id = UNSET
        else:
            granted_by_employee_id = self.granted_by_employee_id

        source_item_id: None | str | Unset
        if isinstance(self.source_item_id, Unset):
            source_item_id = UNSET
        else:
            source_item_id = self.source_item_id

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        revoked_utc: None | str | Unset
        if isinstance(self.revoked_utc, Unset):
            revoked_utc = UNSET
        elif isinstance(self.revoked_utc, datetime.datetime):
            revoked_utc = utc_text(self.revoked_utc)
        else:
            revoked_utc = self.revoked_utc

        revoked_by_user_id: None | str | Unset
        if isinstance(self.revoked_by_user_id, Unset):
            revoked_by_user_id = UNSET
        else:
            revoked_by_user_id = self.revoked_by_user_id

        stopped_notice_utc: None | str | Unset
        if isinstance(self.stopped_notice_utc, Unset):
            stopped_notice_utc = UNSET
        elif isinstance(self.stopped_notice_utc, datetime.datetime):
            stopped_notice_utc = utc_text(self.stopped_notice_utc)
        else:
            stopped_notice_utc = self.stopped_notice_utc

        from_proposal_id: None | str | Unset
        if isinstance(self.from_proposal_id, Unset):
            from_proposal_id = UNSET
        else:
            from_proposal_id = self.from_proposal_id

        last_used_utc: None | str | Unset
        if isinstance(self.last_used_utc, Unset):
            last_used_utc = UNSET
        elif isinstance(self.last_used_utc, datetime.datetime):
            last_used_utc = utc_text(self.last_used_utc)
        else:
            last_used_utc = self.last_used_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "EmployeeId": employee_id,
                "Kind": kind,
                "Scopes": scopes,
                "Delegable": delegable,
                "TrialRequired": trial_required,
                "AfterUntrusted": after_untrusted,
                "State": state,
                "CreatedUtc": created_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if parallel_limit is not UNSET:
            field_dict["ParallelLimit"] = parallel_limit
        if headcount_limit is not UNSET:
            field_dict["HeadcountLimit"] = headcount_limit
        if depth_limit is not UNSET:
            field_dict["DepthLimit"] = depth_limit
        if retune_limit is not UNSET:
            field_dict["RetuneLimit"] = retune_limit
        if retune_period_hours is not UNSET:
            field_dict["RetunePeriodHours"] = retune_period_hours
        if rate_per_hour is not UNSET:
            field_dict["RatePerHour"] = rate_per_hour
        if granted_by_user_id is not UNSET:
            field_dict["GrantedByUserId"] = granted_by_user_id
        if granted_by_employee_id is not UNSET:
            field_dict["GrantedByEmployeeId"] = granted_by_employee_id
        if source_item_id is not UNSET:
            field_dict["SourceItemId"] = source_item_id
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if revoked_utc is not UNSET:
            field_dict["RevokedUtc"] = revoked_utc
        if revoked_by_user_id is not UNSET:
            field_dict["RevokedByUserId"] = revoked_by_user_id
        if stopped_notice_utc is not UNSET:
            field_dict["StoppedNoticeUtc"] = stopped_notice_utc
        if from_proposal_id is not UNSET:
            field_dict["FromProposalId"] = from_proposal_id
        if last_used_utc is not UNSET:
            field_dict["LastUsedUtc"] = last_used_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_scope import AuthorityScope  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        employee_id = d.pop("EmployeeId")

        kind = AuthorityKindEnum(d.pop("Kind"))

        scopes = []
        _scopes = d.pop("Scopes")
        for scopes_item_data in _scopes:
            scopes_item = AuthorityScope.from_dict(scopes_item_data)

            scopes.append(scopes_item)

        delegable = d.pop("Delegable")

        trial_required = d.pop("TrialRequired")

        after_untrusted = d.pop("AfterUntrusted")

        state = AuthorityItemStateEnum(d.pop("State"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_parallel_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        parallel_limit = _parse_parallel_limit(d.pop("ParallelLimit", UNSET))

        def _parse_headcount_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        headcount_limit = _parse_headcount_limit(d.pop("HeadcountLimit", UNSET))

        def _parse_depth_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        depth_limit = _parse_depth_limit(d.pop("DepthLimit", UNSET))

        def _parse_retune_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        retune_limit = _parse_retune_limit(d.pop("RetuneLimit", UNSET))

        def _parse_retune_period_hours(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        retune_period_hours = _parse_retune_period_hours(d.pop("RetunePeriodHours", UNSET))

        def _parse_rate_per_hour(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        rate_per_hour = _parse_rate_per_hour(d.pop("RatePerHour", UNSET))

        def _parse_granted_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        granted_by_user_id = _parse_granted_by_user_id(d.pop("GrantedByUserId", UNSET))

        def _parse_granted_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        granted_by_employee_id = _parse_granted_by_employee_id(d.pop("GrantedByEmployeeId", UNSET))

        def _parse_source_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_item_id = _parse_source_item_id(d.pop("SourceItemId", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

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

        def _parse_revoked_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                revoked_utc_type_0 = datetime.datetime.fromisoformat(data)

                return revoked_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        revoked_utc = _parse_revoked_utc(d.pop("RevokedUtc", UNSET))

        def _parse_revoked_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revoked_by_user_id = _parse_revoked_by_user_id(d.pop("RevokedByUserId", UNSET))

        def _parse_stopped_notice_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                stopped_notice_utc_type_0 = datetime.datetime.fromisoformat(data)

                return stopped_notice_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        stopped_notice_utc = _parse_stopped_notice_utc(d.pop("StoppedNoticeUtc", UNSET))

        def _parse_from_proposal_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        from_proposal_id = _parse_from_proposal_id(d.pop("FromProposalId", UNSET))

        def _parse_last_used_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_used_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_used_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_used_utc = _parse_last_used_utc(d.pop("LastUsedUtc", UNSET))

        authority_item = cls(
            id=id,
            employee_id=employee_id,
            kind=kind,
            scopes=scopes,
            delegable=delegable,
            trial_required=trial_required,
            after_untrusted=after_untrusted,
            state=state,
            created_utc=created_utc,
            tenant_id=tenant_id,
            parallel_limit=parallel_limit,
            headcount_limit=headcount_limit,
            depth_limit=depth_limit,
            retune_limit=retune_limit,
            retune_period_hours=retune_period_hours,
            rate_per_hour=rate_per_hour,
            granted_by_user_id=granted_by_user_id,
            granted_by_employee_id=granted_by_employee_id,
            source_item_id=source_item_id,
            reason=reason,
            expires_utc=expires_utc,
            revoked_utc=revoked_utc,
            revoked_by_user_id=revoked_by_user_id,
            stopped_notice_utc=stopped_notice_utc,
            from_proposal_id=from_proposal_id,
            last_used_utc=last_used_utc,
        )

        authority_item.additional_properties = d
        return authority_item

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
