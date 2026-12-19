from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.release_condition_enum import ReleaseConditionEnum
from ..models.release_run_state_enum import ReleaseRunStateEnum
from ..models.release_stage_enum import ReleaseStageEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.release_package import ReleasePackage


T = TypeVar("T", bound="ReleaseRun")

_WIRE_NAMES = camel_names(
    "ReleaseId",
    "TenantId",
    "VesselId",
    "Stage",
    "State",
    "DryRun",
    "PublishAttempts",
    "PublishConsent",
    "ConfirmAttempts",
    "CreatedUtc",
    "LastUpdateUtc",
    "Packages",
    "UserId",
    "LineageId",
    "HarborId",
    "EmployeeId",
    "VerifierEmployeeId",
    "BranchName",
    "BaseCommit",
    "ReleaseCommit",
    "VerifiedCommit",
    "ChangeSetHash",
    "PreviousTag",
    "PreviousVersion",
    "ProposedVersion",
    "ProposalReason",
    "ApprovedVersion",
    "ApprovedByUserId",
    "ApprovalId",
    "PrepareMissionId",
    "VerifyMissionId",
    "PublishMissionId",
    "PublishRegistryId",
    "StageEnteredUtc",
    "NextCheckUtc",
    "BlockedCondition",
    "Message",
    "TagPushedUtc",
    "CompletedUtc",
)


@_attrs_define
class ReleaseRun:
    """
    Attributes:
        release_id (str):
        tenant_id (str):
        vessel_id (str):
        stage (ReleaseStageEnum):
        state (ReleaseRunStateEnum):
        dry_run (bool):
        publish_attempts (int):
        publish_consent (bool):
        confirm_attempts (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        packages (list[ReleasePackage]):
        user_id (None | str | Unset):
        lineage_id (None | str | Unset):
        harbor_id (None | str | Unset):
        employee_id (None | str | Unset):
        verifier_employee_id (None | str | Unset):
        branch_name (None | str | Unset):
        base_commit (None | str | Unset):
        release_commit (None | str | Unset):
        verified_commit (None | str | Unset):
        change_set_hash (None | str | Unset):
        previous_tag (None | str | Unset):
        previous_version (None | str | Unset):
        proposed_version (None | str | Unset):
        proposal_reason (None | str | Unset):
        approved_version (None | str | Unset):
        approved_by_user_id (None | str | Unset):
        approval_id (None | str | Unset):
        prepare_mission_id (None | str | Unset):
        verify_mission_id (None | str | Unset):
        publish_mission_id (None | str | Unset):
        publish_registry_id (None | str | Unset):
        stage_entered_utc (datetime.datetime | None | Unset):
        next_check_utc (datetime.datetime | None | Unset):
        blocked_condition (None | ReleaseConditionEnum | Unset):
        message (None | str | Unset):
        tag_pushed_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
    """

    release_id: str
    tenant_id: str
    vessel_id: str
    stage: ReleaseStageEnum
    state: ReleaseRunStateEnum
    dry_run: bool
    publish_attempts: int
    publish_consent: bool
    confirm_attempts: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    packages: list[ReleasePackage]
    user_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    verifier_employee_id: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    base_commit: None | str | Unset = UNSET
    release_commit: None | str | Unset = UNSET
    verified_commit: None | str | Unset = UNSET
    change_set_hash: None | str | Unset = UNSET
    previous_tag: None | str | Unset = UNSET
    previous_version: None | str | Unset = UNSET
    proposed_version: None | str | Unset = UNSET
    proposal_reason: None | str | Unset = UNSET
    approved_version: None | str | Unset = UNSET
    approved_by_user_id: None | str | Unset = UNSET
    approval_id: None | str | Unset = UNSET
    prepare_mission_id: None | str | Unset = UNSET
    verify_mission_id: None | str | Unset = UNSET
    publish_mission_id: None | str | Unset = UNSET
    publish_registry_id: None | str | Unset = UNSET
    stage_entered_utc: datetime.datetime | None | Unset = UNSET
    next_check_utc: datetime.datetime | None | Unset = UNSET
    blocked_condition: None | ReleaseConditionEnum | Unset = UNSET
    message: None | str | Unset = UNSET
    tag_pushed_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        release_id = self.release_id

        tenant_id = self.tenant_id

        vessel_id = self.vessel_id

        stage = self.stage.value

        state = self.state.value

        dry_run = self.dry_run

        publish_attempts = self.publish_attempts

        publish_consent = self.publish_consent

        confirm_attempts = self.confirm_attempts

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        packages = []
        for packages_item_data in self.packages:
            packages_item = packages_item_data.to_dict()
            packages.append(packages_item)

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        verifier_employee_id: None | str | Unset
        if isinstance(self.verifier_employee_id, Unset):
            verifier_employee_id = UNSET
        else:
            verifier_employee_id = self.verifier_employee_id

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        base_commit: None | str | Unset
        if isinstance(self.base_commit, Unset):
            base_commit = UNSET
        else:
            base_commit = self.base_commit

        release_commit: None | str | Unset
        if isinstance(self.release_commit, Unset):
            release_commit = UNSET
        else:
            release_commit = self.release_commit

        verified_commit: None | str | Unset
        if isinstance(self.verified_commit, Unset):
            verified_commit = UNSET
        else:
            verified_commit = self.verified_commit

        change_set_hash: None | str | Unset
        if isinstance(self.change_set_hash, Unset):
            change_set_hash = UNSET
        else:
            change_set_hash = self.change_set_hash

        previous_tag: None | str | Unset
        if isinstance(self.previous_tag, Unset):
            previous_tag = UNSET
        else:
            previous_tag = self.previous_tag

        previous_version: None | str | Unset
        if isinstance(self.previous_version, Unset):
            previous_version = UNSET
        else:
            previous_version = self.previous_version

        proposed_version: None | str | Unset
        if isinstance(self.proposed_version, Unset):
            proposed_version = UNSET
        else:
            proposed_version = self.proposed_version

        proposal_reason: None | str | Unset
        if isinstance(self.proposal_reason, Unset):
            proposal_reason = UNSET
        else:
            proposal_reason = self.proposal_reason

        approved_version: None | str | Unset
        if isinstance(self.approved_version, Unset):
            approved_version = UNSET
        else:
            approved_version = self.approved_version

        approved_by_user_id: None | str | Unset
        if isinstance(self.approved_by_user_id, Unset):
            approved_by_user_id = UNSET
        else:
            approved_by_user_id = self.approved_by_user_id

        approval_id: None | str | Unset
        if isinstance(self.approval_id, Unset):
            approval_id = UNSET
        else:
            approval_id = self.approval_id

        prepare_mission_id: None | str | Unset
        if isinstance(self.prepare_mission_id, Unset):
            prepare_mission_id = UNSET
        else:
            prepare_mission_id = self.prepare_mission_id

        verify_mission_id: None | str | Unset
        if isinstance(self.verify_mission_id, Unset):
            verify_mission_id = UNSET
        else:
            verify_mission_id = self.verify_mission_id

        publish_mission_id: None | str | Unset
        if isinstance(self.publish_mission_id, Unset):
            publish_mission_id = UNSET
        else:
            publish_mission_id = self.publish_mission_id

        publish_registry_id: None | str | Unset
        if isinstance(self.publish_registry_id, Unset):
            publish_registry_id = UNSET
        else:
            publish_registry_id = self.publish_registry_id

        stage_entered_utc: None | str | Unset
        if isinstance(self.stage_entered_utc, Unset):
            stage_entered_utc = UNSET
        elif isinstance(self.stage_entered_utc, datetime.datetime):
            stage_entered_utc = utc_text(self.stage_entered_utc)
        else:
            stage_entered_utc = self.stage_entered_utc

        next_check_utc: None | str | Unset
        if isinstance(self.next_check_utc, Unset):
            next_check_utc = UNSET
        elif isinstance(self.next_check_utc, datetime.datetime):
            next_check_utc = utc_text(self.next_check_utc)
        else:
            next_check_utc = self.next_check_utc

        blocked_condition: None | str | Unset
        if isinstance(self.blocked_condition, Unset):
            blocked_condition = UNSET
        elif isinstance(self.blocked_condition, ReleaseConditionEnum):
            blocked_condition = self.blocked_condition.value
        else:
            blocked_condition = self.blocked_condition

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        tag_pushed_utc: None | str | Unset
        if isinstance(self.tag_pushed_utc, Unset):
            tag_pushed_utc = UNSET
        elif isinstance(self.tag_pushed_utc, datetime.datetime):
            tag_pushed_utc = utc_text(self.tag_pushed_utc)
        else:
            tag_pushed_utc = self.tag_pushed_utc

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
                "ReleaseId": release_id,
                "TenantId": tenant_id,
                "VesselId": vessel_id,
                "Stage": stage,
                "State": state,
                "DryRun": dry_run,
                "PublishAttempts": publish_attempts,
                "PublishConsent": publish_consent,
                "ConfirmAttempts": confirm_attempts,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
                "Packages": packages,
            }
        )
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if verifier_employee_id is not UNSET:
            field_dict["VerifierEmployeeId"] = verifier_employee_id
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if base_commit is not UNSET:
            field_dict["BaseCommit"] = base_commit
        if release_commit is not UNSET:
            field_dict["ReleaseCommit"] = release_commit
        if verified_commit is not UNSET:
            field_dict["VerifiedCommit"] = verified_commit
        if change_set_hash is not UNSET:
            field_dict["ChangeSetHash"] = change_set_hash
        if previous_tag is not UNSET:
            field_dict["PreviousTag"] = previous_tag
        if previous_version is not UNSET:
            field_dict["PreviousVersion"] = previous_version
        if proposed_version is not UNSET:
            field_dict["ProposedVersion"] = proposed_version
        if proposal_reason is not UNSET:
            field_dict["ProposalReason"] = proposal_reason
        if approved_version is not UNSET:
            field_dict["ApprovedVersion"] = approved_version
        if approved_by_user_id is not UNSET:
            field_dict["ApprovedByUserId"] = approved_by_user_id
        if approval_id is not UNSET:
            field_dict["ApprovalId"] = approval_id
        if prepare_mission_id is not UNSET:
            field_dict["PrepareMissionId"] = prepare_mission_id
        if verify_mission_id is not UNSET:
            field_dict["VerifyMissionId"] = verify_mission_id
        if publish_mission_id is not UNSET:
            field_dict["PublishMissionId"] = publish_mission_id
        if publish_registry_id is not UNSET:
            field_dict["PublishRegistryId"] = publish_registry_id
        if stage_entered_utc is not UNSET:
            field_dict["StageEnteredUtc"] = stage_entered_utc
        if next_check_utc is not UNSET:
            field_dict["NextCheckUtc"] = next_check_utc
        if blocked_condition is not UNSET:
            field_dict["BlockedCondition"] = blocked_condition
        if message is not UNSET:
            field_dict["Message"] = message
        if tag_pushed_utc is not UNSET:
            field_dict["TagPushedUtc"] = tag_pushed_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.release_package import ReleasePackage  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        release_id = d.pop("ReleaseId")

        tenant_id = d.pop("TenantId")

        vessel_id = d.pop("VesselId")

        stage = ReleaseStageEnum(d.pop("Stage"))

        state = ReleaseRunStateEnum(d.pop("State"))

        dry_run = d.pop("DryRun")

        publish_attempts = d.pop("PublishAttempts")

        publish_consent = d.pop("PublishConsent")

        confirm_attempts = d.pop("ConfirmAttempts")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        packages = []
        _packages = d.pop("Packages")
        for packages_item_data in _packages:
            packages_item = ReleasePackage.from_dict(packages_item_data)

            packages.append(packages_item)

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_verifier_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verifier_employee_id = _parse_verifier_employee_id(d.pop("VerifierEmployeeId", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_base_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        base_commit = _parse_base_commit(d.pop("BaseCommit", UNSET))

        def _parse_release_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        release_commit = _parse_release_commit(d.pop("ReleaseCommit", UNSET))

        def _parse_verified_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verified_commit = _parse_verified_commit(d.pop("VerifiedCommit", UNSET))

        def _parse_change_set_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        change_set_hash = _parse_change_set_hash(d.pop("ChangeSetHash", UNSET))

        def _parse_previous_tag(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        previous_tag = _parse_previous_tag(d.pop("PreviousTag", UNSET))

        def _parse_previous_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        previous_version = _parse_previous_version(d.pop("PreviousVersion", UNSET))

        def _parse_proposed_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        proposed_version = _parse_proposed_version(d.pop("ProposedVersion", UNSET))

        def _parse_proposal_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        proposal_reason = _parse_proposal_reason(d.pop("ProposalReason", UNSET))

        def _parse_approved_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        approved_version = _parse_approved_version(d.pop("ApprovedVersion", UNSET))

        def _parse_approved_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        approved_by_user_id = _parse_approved_by_user_id(d.pop("ApprovedByUserId", UNSET))

        def _parse_approval_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        approval_id = _parse_approval_id(d.pop("ApprovalId", UNSET))

        def _parse_prepare_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prepare_mission_id = _parse_prepare_mission_id(d.pop("PrepareMissionId", UNSET))

        def _parse_verify_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        verify_mission_id = _parse_verify_mission_id(d.pop("VerifyMissionId", UNSET))

        def _parse_publish_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        publish_mission_id = _parse_publish_mission_id(d.pop("PublishMissionId", UNSET))

        def _parse_publish_registry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        publish_registry_id = _parse_publish_registry_id(d.pop("PublishRegistryId", UNSET))

        def _parse_stage_entered_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                stage_entered_utc_type_0 = datetime.datetime.fromisoformat(data)

                return stage_entered_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        stage_entered_utc = _parse_stage_entered_utc(d.pop("StageEnteredUtc", UNSET))

        def _parse_next_check_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                next_check_utc_type_0 = datetime.datetime.fromisoformat(data)

                return next_check_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        next_check_utc = _parse_next_check_utc(d.pop("NextCheckUtc", UNSET))

        def _parse_blocked_condition(data: object) -> None | ReleaseConditionEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                blocked_condition_type_0 = ReleaseConditionEnum(data)

                return blocked_condition_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ReleaseConditionEnum | Unset, data)

        blocked_condition = _parse_blocked_condition(d.pop("BlockedCondition", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_tag_pushed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                tag_pushed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return tag_pushed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        tag_pushed_utc = _parse_tag_pushed_utc(d.pop("TagPushedUtc", UNSET))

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

        release_run = cls(
            release_id=release_id,
            tenant_id=tenant_id,
            vessel_id=vessel_id,
            stage=stage,
            state=state,
            dry_run=dry_run,
            publish_attempts=publish_attempts,
            publish_consent=publish_consent,
            confirm_attempts=confirm_attempts,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            packages=packages,
            user_id=user_id,
            lineage_id=lineage_id,
            harbor_id=harbor_id,
            employee_id=employee_id,
            verifier_employee_id=verifier_employee_id,
            branch_name=branch_name,
            base_commit=base_commit,
            release_commit=release_commit,
            verified_commit=verified_commit,
            change_set_hash=change_set_hash,
            previous_tag=previous_tag,
            previous_version=previous_version,
            proposed_version=proposed_version,
            proposal_reason=proposal_reason,
            approved_version=approved_version,
            approved_by_user_id=approved_by_user_id,
            approval_id=approval_id,
            prepare_mission_id=prepare_mission_id,
            verify_mission_id=verify_mission_id,
            publish_mission_id=publish_mission_id,
            publish_registry_id=publish_registry_id,
            stage_entered_utc=stage_entered_utc,
            next_check_utc=next_check_utc,
            blocked_condition=blocked_condition,
            message=message,
            tag_pushed_utc=tag_pushed_utc,
            completed_utc=completed_utc,
        )

        release_run.additional_properties = d
        return release_run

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
