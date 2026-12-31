#!/usr/bin/env bash
# Lets this repo's main branch, and nothing else, update Firebase and publish to Google Play.
# There is no key to store or leak: GitHub proves who it is each time it runs.
# Run it once in Google Cloud Shell. Running it again changes nothing.
set -euo pipefail

PROJECT=family-chores-9da06
NUMBER=519595844846
REPO_ID=1498779789
ACCOUNT="github-deploy@$PROJECT.iam.gserviceaccount.com"
POOL="projects/$NUMBER/locations/global/workloadIdentityPools/github"

gcloud config set project "$PROJECT"
gcloud services enable iamcredentials.googleapis.com sts.googleapis.com androidpublisher.googleapis.com

gcloud iam service-accounts describe "$ACCOUNT" > /dev/null 2>&1 ||
  gcloud iam service-accounts create github-deploy --display-name="GitHub, main branch of Chores"

gcloud iam workload-identity-pools describe github --location=global > /dev/null 2>&1 ||
  gcloud iam workload-identity-pools create github --location=global --display-name="GitHub"

gcloud iam workload-identity-pools providers describe chores --location=global --workload-identity-pool=github > /dev/null 2>&1 ||
  gcloud iam workload-identity-pools providers create-oidc chores \
    --location=global --workload-identity-pool=github --display-name="Chores, main branch" \
    --issuer-uri=https://token.actions.githubusercontent.com \
    --attribute-mapping="google.subject=assertion.sub,attribute.repository_id=assertion.repository_id" \
    --attribute-condition="assertion.repository_id == '$REPO_ID' && assertion.ref == 'refs/heads/main'"

# A new account can take a few seconds to be usable.
for try in 1 2 3 4 5; do
  gcloud iam service-accounts add-iam-policy-binding "$ACCOUNT" --role=roles/iam.workloadIdentityUser \
    --member="principalSet://iam.googleapis.com/$POOL/attribute.repository_id/$REPO_ID" > /dev/null && break
  [ "$try" -lt 5 ] && sleep 10 || exit 1
done

for role in cloudfunctions.admin run.admin cloudscheduler.admin eventarc.admin artifactregistry.admin \
  firebaserules.admin datastore.indexAdmin firebase.viewer serviceusage.serviceUsageAdmin; do
  gcloud projects add-iam-policy-binding "$PROJECT" --role="roles/$role" \
    --member="serviceAccount:$ACCOUNT" --condition=None > /dev/null
  echo "Allowed: $role"
done

# Deploying functions means acting as the accounts they run and are set up with.
for owner in "$NUMBER-compute@developer.gserviceaccount.com" "$PROJECT@appspot.gserviceaccount.com"; do
  gcloud iam service-accounts add-iam-policy-binding "$owner" \
    --role=roles/iam.serviceAccountUser --member="serviceAccount:$ACCOUNT" > /dev/null
done

echo "All set."
